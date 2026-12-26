using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// A click-through swatch behind an isolated fox gives us a known colour at the
// transparent corners. No cursor replacement, input injection or screen capture.
static class OverlayTests
{
    delegate bool EachWindow(IntPtr h, IntPtr data);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, EachWindow visit, IntPtr data);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Native.RECT rect);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc, int x, int y);

    static readonly Stopwatch time = new Stopwatch();
    static int frames, badAlpha, maxGap, calls, other, busy, peak;
    static long last, started, finished;
    static IntPtr hwnd;
    const int Delay = 8000;

    static void SlowQuery()
    {
        int active = Interlocked.Increment(ref busy);
        peak = Math.Max(peak, active);
        if (Interlocked.Increment(ref calls) == 1)
        {
            Interlocked.Exchange(ref started, time.ElapsedMilliseconds);
            Thread.Sleep(Delay);
            Interlocked.Exchange(ref finished, time.ElapsedMilliseconds);
        }
        Interlocked.Decrement(ref busy);
    }

    static void Frame(double _, Surface s, Follower f)
    {
        if (hwnd == IntPtr.Zero)
            EnumThreadWindows(GetCurrentThreadId(), (h, data) =>
            {
                if (!(NativeWindow.FromHandle(h) is Layer)) return true;
                hwnd = h;
                return false;
            }, IntPtr.Zero);
        long now = time.ElapsedMilliseconds;
        if (last != 0 && now > 2000) maxGap = Math.Max(maxGap, (int)(now - last));
        last = now;
        foreach (int i in new[] { 0, s.w - 1, (s.h - 1) * s.w, s.h * s.w - 1 })
            if (Marshal.ReadByte(s.bits, 4 * i + 3) != 0) badAlpha++;
        Interlocked.Increment(ref frames);
    }

    static int CheckQueries()
    {
        var volume = new Overlay.Poll<float?>(SystemVolume.Read);
        var screen = new Overlay.Poll<int>(() => Native.SHQueryUserNotificationState(out _));
        volume.Request(); screen.Request();
        float? level = null;
        int result = -1;
        if (!SpinWait.SpinUntil(() => volume.TryTake(out level), 5000) ||
            !SpinWait.SpinUntil(() => screen.TryTake(out result), 5000) || result != 0) return 1;
        Console.WriteLine($"System queries completed. Audio endpoint available={level.HasValue}");
        using (var release = new ManualResetEventSlim())
        {
            int count = 0;
            var delayed = new Overlay.Poll<int>(() =>
            {
                int attempt = Interlocked.Increment(ref count);
                if (attempt == 1) release.Wait(3000);
                if (attempt == 2) throw new InvalidOperationException("Simulated device change");
                return attempt;
            });
            delayed.Request();
            delayed.BeginSession();
            for (int i = 0; i < 100; i++) delayed.Request();
            release.Set();
            int value = 0;
            bool received = SpinWait.SpinUntil(() =>
            {
                if (delayed.TryTake(out value)) return true;
                delayed.Request();
                return false;
            }, 5000);
            if (!received || value != 3 || count != 3) return 1;
        }
        Console.WriteLine("PASS stale result ignored, single in-flight query, retry after failure");
        return 0;
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2 || (args.Length == 2 && args[1] != Style.DragonId) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CATCURSOR_DIR"))) return 2;
        if (args[0] == "queries") return CheckQueries();
        bool shell = args[0] == "shell", idle = args[0] == "idle";
        if (!shell && !idle && args[0] != "volume") return 2;
        var model = new Model();
        model.set.size = 73.7272727272727;
        model.set.hidePointer = model.set.hideTyping = model.set.sounds = false;
        model.Select(args.Length == 2 ? Style.DragonId : "fox");
        // The live application renders the tray icon before starting its overlay.
        using (Still.Head(model.Current, 24)) { }
        bool ShouldBlock() => !idle && time.ElapsedMilliseconds >= 2600 && Volatile.Read(ref frames) > 4;
        float? Volume() { if (!shell && ShouldBlock()) SlowQuery(); else if (shell) Interlocked.Increment(ref other); return 0.4f; }
        bool Screen() { if (shell && ShouldBlock()) SlowQuery(); else if (!shell) Interlocked.Increment(ref other); return false; }
        var overlay = new Overlay(model, Volume, Screen) { watch = Frame };
        var bounds = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        int x = bounds.Right - 242, y = bounds.Bottom - 218;
        double dpi = Native.Scale(new Native.POINT { x = x, y = y });
        overlay.script = _ => new MouseSample { p = new P2((x + (time.ElapsedMilliseconds > 11000 ? 148 : 100)) / dpi, -(y + 128) / dpi) };
        int observed = 0, black = 0, correct = 0, hung = 0, during = 0, otherDuring = 0, atStart = -1, otherStart = 0;
        using (var back = new Layer(false))
        {
            var surface = back.Canvas(232, 206);
            using (var g = Graphics.FromImage(surface.bmp)) g.Clear(Color.FromArgb(40, 60, 84));
            back.Present(x, y, 1); back.Show(true); back.Show(true);
            time.Start();
            overlay.Start();
            try
            {
                while (time.ElapsedMilliseconds < 12100)
                {
                    while (Native.PeekMessage(out var msg, IntPtr.Zero, 0, 0, 1)) { Native.TranslateMessage(ref msg); Native.DispatchMessage(ref msg); }
                    long now = time.ElapsedMilliseconds;
                    bool waiting = Interlocked.Read(ref started) > 0 && Interlocked.Read(ref finished) == 0;
                    if (waiting && atStart < 0) { atStart = Volatile.Read(ref frames); otherStart = Volatile.Read(ref other); }
                    if (waiting) { during = Volatile.Read(ref frames) - atStart; otherDuring = Volatile.Read(ref other) - otherStart; }
                    if (now > 2000 && hwnd != IntPtr.Zero && GetWindowRect(hwnd, out var r))
                    {
                        if (waiting) PostMessage(hwnd, 0, IntPtr.Zero, IntPtr.Zero);
                        if (IsHungAppWindow(hwnd)) hung++;
                        int px = r.l + 6, py = r.t + 6;
                        if (px >= x && py >= y && px < x + surface.w && py < y + surface.h)
                        {
                            var dc = GetDC(IntPtr.Zero);
                            uint col = GetPixel(dc, px, py);
                            ReleaseDC(IntPtr.Zero, dc);
                            if (col == 0) black++;
                            if (col == 0x543c28) correct++;
                            observed++;
                        }
                    }
                    Thread.Sleep(50);
                }
            }
            finally { overlay.Stop(); }
        }
        Console.WriteLine($"scenario={args[0]} elapsed={time.ElapsedMilliseconds}ms frames={frames} maxGap={maxGap}ms cornerAlphaErrors={badAlpha} hungSamples={hung}");
        Console.WriteLine($"desktopSamples={observed} backgroundMatched={correct} black={black} delayedMs={finished-started} framesDuringDelay={during} otherQueries={otherDuring} peakConcurrent={peak}");
        if (overlay.failed != null) { Console.WriteLine(overlay.failed); return 2; }
        bool ok = observed > 80 && correct > observed * .85 && black == 0 && badAlpha == 0 && hung == 0 && maxGap < 1500 && frames > 100;
        return ok && (idle || (peak == 1 && finished - started >= Delay - 10 && during > 80 && otherDuring > 5)) ? 0 : 1;
    }
}

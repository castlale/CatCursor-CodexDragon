using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

// Off-screen only. Never start Program, the overlay, a cursor hook or the sound player.
static class DragonTests
{
    static int failures;
    static void Check(bool ok, string name)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) failures++;
    }

    [STAThread]
    static int Main(string[] args)
    {
        var profile = Environment.GetEnvironmentVariable("CATCURSOR_DIR");
        if (args.Length != 1 || string.IsNullOrWhiteSpace(profile) || !Path.IsPathRooted(profile))
        {
            Console.Error.WriteLine("Use DragonTests.exe <output-directory> with an absolute test CATCURSOR_DIR.");
            return 2;
        }
        // Give this run a private profile even if another suite already used the supplied test folder.
        string isolated = Path.Combine(profile, "dragon-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("CATCURSOR_DIR", isolated);
        try
        {
            if (Store.Folder != isolated) throw new InvalidOperationException("Test profile was not applied.");
            string dir = Directory.CreateDirectory(args[0]).FullName;
            var s = Style.Builtins.Single(x => x.id == "codexDragon");
            Check(s.IsDragon && s.animal == Animal.picture && Style.Builtins.Count(x => x.IsDragon) == 1, "unique built-in and legacy fallback");
            var model = new Model();
            var sample = Style.Builtins.First(x => x.id == "fox").Copy();
            sample.SelectCharacter(s.CharacterIndex);
            Check(sample.IsDragon && sample.Title.Length > 0, "select dragon through character picker");
            sample.SelectCharacter((int)Animal.picture);
            Check(!sample.IsDragon && sample.animal == Animal.picture, "return to ordinary picture");
            model.Select(s.id);
            model.Save();
            Check(new Model().Current.id == s.id, "built-in selection survives reload");
            model.Duplicate();
            model.Edit(x => x.outlineWidth = 0.55f);
            model.Save();
            var again = new Model();
            Check(again.custom.Count == 1 && again.Current.IsDragon && again.Current.Key == model.Current.Key &&
                !again.Current.IsBuiltin && again.Current.outlineWidth != s.outlineWidth, "editable copy persists without changing built-in");
            var copy = again.Current;
            again.Select("fox");
            Check(!again.Current.IsDragon && again.Current.animal == Animal.fox, "switch back to fox");
            Pointers(s, copy, again.Current, dir);
            Render(s, dir);
            Sequence(s);
            Bench(s);
            return failures == 0 ? 0 : 1;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Pointers(Style dragon, Style copy, Style fox, string dir)
    {
        var settings = new Settings();
        PointerMode Mode(Style s, bool away = false, bool typing = false) => SystemPointer.Mode(settings, s, away, typing);
        Check(Mode(dragon) == PointerMode.Ticket && Mode(copy) == PointerMode.Ticket, "ticket for both dragons");
        Check(Mode(fox) == PointerMode.Dot, "fox keeps the dot");
        Check(Mode(dragon, away: true) == PointerMode.Own, "restore pointer while away");
        Check(Mode(dragon, typing: true) == PointerMode.TicketTyping, "typing hides the ordinary ticket but keeps editing tools");
        Check(Mode(fox, typing: true) == PointerMode.Hidden, "typing hides the fox dot");
        settings.showDot = false;
        Check(Mode(dragon) == PointerMode.Hidden, "hide click marker");
        Check(Mode(dragon, typing: true) == PointerMode.Hidden, "typing respects a disabled marker");
        settings.hidePointer = false;
        Check(Mode(dragon) == PointerMode.Own, "system arrow takes priority");

        foreach (int n in new[] { 32, 40, 48, 64 }) Tickets(n, n / 32.0, dir);
        Tickets(32, 3, null);
    }

    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor, out Native.ICONINFO info);

    static void Tickets(int n, double scale, string dir)
    {
        var samples = new List<int[]>();
        // Arrow, text, link, NW-SE, NE-SW, horizontal and vertical resize. Coordinates are at 96 dpi.
        foreach (var (id, hx, hy) in new (uint, int, int)[] {
            (32512, 3, 3), (32513, 6, 16), (32649, 8, 3), (32642, 11, 20),
            (32643, 20, 20), (32644, 16, 23), (32645, 7, 16) })
        {
            string name = id == 32512 ? $"ticket-{n}.png" : $"ticket-{id}-{n}.png";
            Ticket(n, scale, dir == null ? null : Path.Combine(dir, name), id, hx, hy, samples);
        }
        Check(samples.Count == 7, $"distinct ticket images {n}px at {scale:P0}");
    }

    // Read the actual cursor back so a flipped bitmap or a misplaced hotspot cannot pass as good art.
    static void Ticket(int n, double scale, string output, uint id, int hx, int hy, List<int[]> samples)
    {
        string label = $"ticket {id} {n}px at {scale:P0}";
        var cursor = SystemPointer.Make(PointerMode.Ticket, scale, n, id);
        if (cursor == IntPtr.Zero) { Check(false, label + " creation"); return; }
        try
        {
            if (!GetIconInfo(cursor, out var info)) { Check(false, label + " metadata"); return; }
            Native.DeleteObject(info.mask);
            Native.DeleteObject(info.color);
            using (var f = new Surface(n, n))
            {
                f.Clear();
                if (!Native.DrawIconEx(f.dc, 0, 0, cursor, n, n, 0, IntPtr.Zero, 3)) { Check(false, label + " draw"); return; }
                Native.GdiFlush();
                if (output != null) f.bmp.Save(output, ImageFormat.Png);
                int x = info.x, y = info.y;
                double z = Math.Min(scale, n / 32.0);
                Check(!info.icon && Math.Abs(x / z - hx) <= 2 && Math.Abs(y / z - hy) <= 2 &&
                    f.bmp.GetPixel(x, y).A >= 192, $"{label} visible hotspot ({x},{y})");
                if (id == 32512)
                    Check(x > 0 && x < n / 5 && y > 0 && y < n / 5 && f.bmp.GetPixel(x, n - 1 - y).A == 0 &&
                        f.bmp.GetPixel(n / 2, n / 2).A >= 128, label + " upright ticket");

                int gold = 0, purple = 0, corners = 0;
                var pixels = new int[n * n];
                for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
                {
                    var c = f.bmp.GetPixel(i, j);
                    pixels[j * n + i] = c.ToArgb();
                    if ((i == 0 || i == n - 1) && (j == 0 || j == n - 1) && c.A == 0) corners++;
                    if (c.A < 192) continue;
                    if (c.R > 200 && c.G > 130 && c.G - c.B > 25) gold++;
                    if (c.B > 170 && c.B - c.R > 20 && c.B - c.G > 30) purple++;
                }
                Check(corners == 4 && gold >= 6 * z * z && purple >= 2 * z * z,
                    $"{label} clear corners={corners} gold={gold} purple={purple}");
                if (!samples.Any(previous => previous.SequenceEqual(pixels))) samples.Add(pixels);
            }
        }
        finally { Native.DestroyIcon(cursor); }
    }

    static float Time(Act act)
    {
        switch (act)
        {
            case Act.leftPaw: case Act.rightPaw: case Act.bothPaws: return .14f;
            case Act.sleep: return 2.1f;
            case Act.fall: return 1.25f;
            case Act.roll: return .29f;
            case Act.wake: return .46f;
            case Act.stretch: return .67f;
            case Act.meow: return .38f;
            default: return .52f;
        }
    }

    // The background of the badge/icon is already opaque. Require light art inside it too.
    static void Icon(string name, Bitmap b, int size)
    {
        using (b)
        {
            int light = 0;
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            {
                var p = b.GetPixel(x, y);
                if (p.A >= 128 && p.R > 180 && p.G > 180 && p.B > 180) light++;
            }
            Check(b.Width == size && b.Height == size && light > size * size / 25, name + " visible " + size + "px");
        }
    }

    static unsafe void Inspect(Surface f, string name)
    {
        int solid = 0, edge = 0;
        var p = (uint*)f.bits;
        for (int y = 0; y < f.h; y++) for (int x = 0; x < f.w; x++)
        {
            uint alpha = p[y * f.w + x] >> 24;
            if (alpha >= 128) solid++;
            if (alpha != 0 && (x == 0 || x == f.w - 1 || y == 0 || y == f.h - 1)) edge++;
        }
        Check(solid > f.w * f.h / 40 && solid < f.w * f.h / 2 && edge == 0, $"{name} solid={solid} edge={edge}");
    }

    static int Difference(Bitmap a, Bitmap b)
    {
        int n = 0;
        for (int y = 0; y < a.Height; y++) for (int x = 0; x < a.Width; x++)
            if (a.GetPixel(x, y) != b.GetPixel(x, y)) n++;
        return n;
    }

    static void Render(Style style, string dir)
    {
        Icon("tray", Still.Head(style, 32), 32);
        Icon("badge", Still.Badge(style, 72), 72);
        Icon("app", Still.AppIcon(style, 128), 128);
        Icon("gallery", Studio.ThumbPicture(style, 144), 144);
        var crop = new RectangleF(55, 44, 130, 130);
        using (var normal = Still.Image(style, scale: 4, crop: crop))
        using (var rig = Still.Image(style, scale: 4, crop: crop, bones: true))
        {
            normal.Save(Path.Combine(dir, "dragon-idle.png"), ImageFormat.Png);
            rig.Save(Path.Combine(dir, "dragon-bones.png"), ImageFormat.Png);
            Check(Difference(normal, rig) > 300, "bone overlay changes the still image");
        }
        var acts = (Act[])Enum.GetValues(typeof(Act));
        Check(acts.Length == 17, "all 17 actions");
        const int w = 240, h = 220, step = h + 22, cols = 6;
        using (var sheet = new Bitmap(cols * w, ((acts.Length + cols) / cols) * step))
        using (var g = Graphics.FromImage(sheet))
        using (var f = new Surface(w, h))
        using (var font = new Font("Segoe UI", 11, FontStyle.Bold))
        {
            var samples = new Dictionary<Act, Bitmap>();
            try
            {
                for (int i = 0; i <= acts.Length; i++)
                {
                    bool bones = i == acts.Length;
                    Act act = bones ? Act.idle : acts[i];
                    string name = bones ? "bones" : act.ToString();
                    var a = new Animator { gait = act == Act.run ? 2.6f : 1.6f };
                    a.play(act);
                    a.seek(Time(act));
                    Still.Live(f, a, style, 1, bones: bones);
                    Inspect(f, name);
                    int x = (i % cols) * w, y = (i / cols) * step;
                    bool dark = (i + i / cols) % 2 == 0;
                    g.FillRectangle(dark ? Brushes.MidnightBlue : Brushes.WhiteSmoke, x, y, w, step);
                    g.DrawImageUnscaled(f.bmp, x, y);
                    g.DrawString(name, font, dark ? Brushes.White : Brushes.Black, x + 12, y + h - 4);
                    if (bones) Check(Difference(samples[Act.idle], f.bmp) > 60, "live bones");
                    else samples.Add(act, new Bitmap(f.bmp));
                }
                foreach (var act in new[] { Act.run, Act.walk, Act.sleep, Act.stretch, Act.loading })
                    Check(Difference(samples[Act.idle], samples[act]) > 250, act + " differs from idle");
                Check(Difference(samples[Act.leftPaw], samples[Act.rightPaw]) > 60, "distinct click sides");
                g.Flush();
                sheet.Save(Path.Combine(dir, "dragon-actions.png"), ImageFormat.Png);
            }
            finally { foreach (var image in samples.Values) image.Dispose(); }
        }
    }

    static unsafe void Sequence(Style s)
    {
        int frames=0, clipped=0, blank=0;
        var a = new Animator();
        using (var f = new Surface(178,164))
        {
            foreach (Act act in Enum.GetValues(typeof(Act)))
            {
                a.gait = act == Act.run ? 2.6f : 1.6f;
                a.play(act,true);
                int steps = (int)Math.Ceiling(30*(act.Duration() ?? 1.6f));
                for (int i=0; i<steps; i++)
                {
                    a.heading = -1.57f + 1.5f*(float)Math.Sin(frames/12.0);
                    a.step(1f/30);
                    Still.Live(f,a,s,.737273f);
                    uint* p = (uint*)f.bits;
                    int count = 0;
                    for (int y=0; y<f.h; y++) for (int x=0; x<f.w; x++)
                        if (p[y*f.w+x] >= 0x80000000)
                        {
                            count++;
                            if (x==0 || x==f.w-1 || y==0 || y==f.h-1) clipped++;
                        }
                    if (count<700) blank++;
                    frames++;
                }
            }
        }
        Check(blank==0 && clipped==0, $"sequence frames={frames} blank={blank} opaque edge pixels={clipped}");
    }

    static void Bench(Style s)
    {
        using (var f = new Surface(178, 164))
        {
            var a = new Animator { gait = 2.6f };
            a.play(Act.run);
            const int count = 120;
            var elapsed = new double[count];
            for (int i = -8; i < count; i++)
            {
                a.step(1f / 60);
                long start = Stopwatch.GetTimestamp();
                Still.Live(f, a, s, .737273f);
                if (i >= 0) elapsed[i] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            }
            Inspect(f, "cursor scale");
            Array.Sort(elapsed);
            Console.WriteLine($"Offscreen run, {count} frames at 178x164: mean {elapsed.Average():F3} ms, p95 {elapsed[(count * 95 / 100) - 1]:F3} ms.");
        }
    }
}

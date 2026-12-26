using System;
using System.Globalization;

// Offline replay only. No real input, windows, timers or user settings.
static class FollowTests
{
    static int failures;
    static void Check(bool ok, int hz, string test)
    {
        if (ok) return;
        Console.Error.WriteLine($"FAIL {hz} Hz {test}");
        failures++;
    }

    static MouseSample At(double x, double y = 500) => new MouseSample { p = new P2(x, y) };

    static Follower Fresh(int hz)
    {
        var f = new Follower { size = 0.72 };
        f.jump(new P2(500, 500));
        for (int i = 0; i < hz; i++) f.step(1.0 / hz, At(500));
        return f;
    }

    // Follower.gap measures the body before stepping, not the updated paw target.
    static double Error(Follower f, MouseSample m)
    {
        var g = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33);
        double k = f.size * f.shrink;
        return M.hypot(f.pos.x + g.x * k - m.p.x, f.pos.y + g.y * k - 1 - m.p.y);
    }

    static void Replay(int hz, bool preview)
    {
        double dt = 1.0 / hz;
        var f = Fresh(hz);
        double steady = 0;
        for (int i = 1; i <= hz; i++)
        {
            var m = At(500 + 2000.0 * i / hz);
            f.step(dt, m);
            if (4 * i > 3 * hz) steady = Math.Max(steady, Error(f, m));
        }
        Check(f.anim.act == Act.run, hz, "fast motion runs");

        // Stop before the automatic turn towards the viewer at 350 ms.
        var stop = At(2500);
        int settled = Error(f, stop) <= 5 ? 0 : 1;
        int frames = (int)(0.35 * hz);
        for (int i = 1; i <= frames; i++)
        {
            f.step(dt, stop);
            if (!(Error(f, stop) <= 5)) settled = i + 1;
        }
        double ms = settled <= frames ? settled * dt * 1000 : double.PositiveInfinity;
        Check(steady < 250 && ms < 350, hz, "finite tracking and eventual catch-up");
        if (preview) Check(steady <= 35 && ms <= 120, hz, "2000 px/s lag or stop time");

        f = Fresh(hz);
        double turn = 0;
        for (int i = 1; i <= hz; i++)
        {
            var m = At(500 + 4000.0 * Math.Min(i, hz - i) / hz);
            f.step(dt, m);
            turn = Math.Max(turn, Error(f, m));
        }
        Check(turn <= (preview ? 80 : 450), hz, "4000 px/s turnaround bounded");

        f = Fresh(hz);
        for (int i = 1; i <= hz; i++) f.step(dt, At(500 + 120.0 * i / hz));
        Check(f.anim.act == Act.walk, hz, "slow motion walks");
        var drag = At(620);
        drag.left = true;
        drag.leftClicks = 1;
        f.step(dt, drag);
        Check(f.anim.act == Act.leftPaw, hz, "left paw");
        drag.leftClicks = 0;
        for (int i = 1; i <= hz / 2; i++)
        {
            drag.p.y = 500 + 2000.0 * i / hz;
            f.step(dt, drag);
        }
        double dragLag = Error(f, drag);
        Check(f.anim.act == Act.drag && dragLag <= (preview ? 35 : 110), hz, "vertical drag");

        foreach (var act in new[] { Act.purr, Act.fall })
        {
            f = Fresh(hz);
            bool gentle = act == Act.purr, seen = false;
            for (int i = 0; i < 2 * hz; i++)
            {
                double phase = 2 * Math.PI * (gentle ? 3 : 4) * i / hz;
                f.step(dt, At(500 + (gentle ? 35 : 150) * Math.Sin(phase)));
                seen |= f.anim.act == act;
            }
            Check(seen, hz, "shake triggers " + act);
        }
        Console.WriteLine($"{hz} Hz | steady peak {steady:F1} px | stop to 5 px {ms:F1} ms | turn peak {turn:F1} px | drag {dragLag:F1} px");
    }

    static void VariableFrames()
    {
        double[] intervals = { 1.0 / 180, 1.0 / 144, .001, .018, .05, .008 };
        double peak = 0, lockedPeak = 0;
        int lockedFrames = 0;
        foreach (double size in new[] { .36, .737272727272727, 1.50 })
        {
            var f = Fresh(180);
            f.size = size;
            double time = 0;
            for (int i = 0; i < 720; i++)
            {
                double dt = intervals[i % intervals.Length];
                time += dt;
                var m = At(500 + 450 * Math.Sin(8 * time), 500 + 400 * Math.Cos(5 * time));
                m.small = i % 180 < 60;
                if (i == 400) f.jump(new P2(-1250, 350));
                bool locked = (f.anim.act == Act.fall || f.anim.act == Act.purr) && !f.anim.finished;
                var oldAct = f.anim.act;
                f.step(dt, m);
                double error = Error(f, m);
                if ((!locked && error > 24.00001) || error > 36.00001)
                    Console.Error.WriteLine($"Out of range {oldAct} -> {f.anim.act}: size {size}, tick {i}, error {error:F2}");
                if (locked) { lockedFrames++; lockedPeak = Math.Max(lockedPeak, error); }
                else peak = Math.Max(peak, error);
            }
        }
        Check(peak <= 24.00001 && lockedFrames > 0 && lockedPeak <= 36.00001, 0, "variable frames / scale / shake envelope");
        Console.WriteLine($"Variable intervals | peak {peak:F1} px | shake {lockedPeak:F1} px | locked samples {lockedFrames}");
    }

    public static int Main(string[] args)
    {
        if (args.Length != 1 || (args[0] != "baseline" && args[0] != "preview")) return 2;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        foreach (int hz in new[] { 60, 144, 180 }) Replay(hz, args[0] == "preview");
        if (args[0] == "preview") VariableFrames();
        Console.WriteLine($"{args[0]} failures={failures}");
        return failures == 0 ? 0 : 1;
    }
}

using static M;

/// Positions in the 428 x 513 drawing, angles clockwise in degrees. L is screen left.
/// Reuse the follower's clock, spring pose, heading and button contact. Sampling must
/// not advance the animation: the studio and tray also ask for individual stills.
internal struct DragonMotion
{
    public float lift, lean, turn, tilt, nod, hair, wingL, wingR;
    public float tailBase, tailMid, tailTip;
    public float armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR;
    public float open, mouth, spin, squat;

    public static DragonMotion Sample(Animator a)
    {
        Pose p = a.pose;
        float t = a.t, time = a.time, phase = 2 * PI * a.phase;
        float side = cos(a.heading), bank = clamp(a.turnRate / 12, -1, 1);
        float breath = sin(time * 2.4f), stride = sin(phase), step = cos(phase);
        // The run compresses the hip by one unit. Its spring keeps wing strokes
        // and flight height continuous when braking or changing to a walk.
        float flight = clamp01(Pose.Rest.hipR - p.hipR);
        float walking = a.act == Act.walk || a.act == Act.drag ? smooth(t / 0.12f) * (1 - flight) : 0;
        float travel = flight + walking;
        float seated = smooth((Pose.Rest.hip.z - p.hip.z - 6) / 10);
        float swing = (11 * walking + 16 * flight) * stride;
        float flap = 3 * sin(time * 2.4f - 0.8f) + 6 * walking * step
                   + flight * (6 + 29 * cos(phase + 0.5f));
        var d = new DragonMotion
        {
            lift = 4 * max(0, p.lift) + flight * 24 + 7 * walking * stride * stride,
            lean = side * (4 * walking + 10 * flight + 3 * a.push) - 3 * bank,
            turn = side * (0.14f + 0.86f * travel) + bank * 0.16f,
            tilt = 5 + 1.6f * sin(time * 1.35f) + 40 * p.headRoll - 4 * flight * side,
            nod = -3 * breath - 30 * p.squash + 4 * travel * sin(phase * 2 - 0.4f),
            hair = 2 * sin(time * 1.55f - 0.7f) + side * (5 * walking + 10 * flight) + 4 * bank,
            squat = seated * 0.7f,
            spin = p.rollY * (180 / PI), // the roll spring unwinds after scrolling ends
            open = a.eyes == EyeMode.closed ? 0 : clamp01(p.eyeOpen),
            mouth = clamp01(p.mouth),
            // The left-facing tail receives the same wave at successively later times.
            tailBase = 5 * sin(time * 1.8f) + flight * 5 + 3 * p.tailSide,
            tailMid = 8 * sin(time * 1.8f - 0.8f) + flight * 6 * stride + 3 * p.tailSideCurl,
            tailTip = 12 * sin(time * 1.8f - 1.6f) - flight * 9 * step,
            armL = breath * 2 - swing * 0.7f + 12 * flight,
            armR = -breath * 2 - swing * 0.7f - 12 * flight,
            elbowL = 9 * max(0, -step) * travel,
            elbowR = -9 * max(0, step) * travel,
            legL = swing + 13 * seated,
            legR = swing - 13 * seated,
            kneeL = 22 * max(0, step) * travel - 9 * seated,
            kneeR = -22 * max(0, -step) * travel + 9 * seated
        };

        switch (a.act)
        {
            case Act.leftPaw: case Act.rightPaw: case Act.bothPaws:
            {
                // Raise, tap, hold at t=0.16, then release. Keep the two hands independent.
                float up = smooth(t / 0.06f) * (1 - smooth((t - 0.06f) / 0.085f));
                float hit = smooth((t - 0.07f) / 0.075f) * (1 - smooth((t - 0.25f) / 0.16f));
                float arm = 49 * up + 14 * hit, elbow = 31 * up - 18 * hit;
                if (a.act != Act.rightPaw) { d.armL += arm; d.elbowL += elbow; }
                if (a.act != Act.leftPaw) { d.armR -= arm; d.elbowR -= elbow; }
                d.lean += (a.act == Act.leftPaw ? -1 : a.act == Act.rightPaw ? 1 : 0) * hit * 7;
                d.squat += 0.38f * hit;
                d.nod += 9 * hit - 5 * up;
                d.open *= 1 - 0.45f * hit;
                flap += 20 * up - 8 * hit;
                break;
            }
            case Act.drag:
                d.lean += 9 * side;
                d.armL = -12; d.armR = 12;
                d.elbowL = -19; d.elbowR = 19;
                d.nod += 8;
                flap += 12;
                break;
            case Act.sit: case Act.loading:
                d.armL -= 14 * seated; d.armR += 14 * seated;
                d.elbowL -= 14 * seated; d.elbowR += 14 * seated;
                if (a.act == Act.loading)
                {
                    d.turn += sin(time * 2.6f) * 0.45f;
                    d.tailTip += 14 * sin(time * 5.2f);
                }
                break;
            case Act.sleep: case Act.wake: case Act.stretch:
            {
                float sleep = a.act == Act.sleep ? smooth((t - 0.4f) / 0.55f)
                            : a.act == Act.wake ? 1 - smooth(t / 0.55f) : 0;
                float stretch = a.act == Act.stretch ? smooth(t / 0.42f) * (1 - smooth((t - 0.85f) / 0.45f))
                              : a.act == Act.wake ? smooth((t - 0.1f) / 0.35f) * (1 - smooth((t - 0.51f) / 0.39f)) : 0;
                d.squat = max(d.squat, sleep);
                d.nod += 16 * sleep - 9 * stretch;
                d.tilt += 8 * sleep - 7 * stretch;
                d.open *= 1 - sleep;
                d.armL += 78 * stretch - 15 * sleep; d.armR -= 78 * stretch - 15 * sleep;
                d.elbowL += 23 * stretch - 20 * sleep; d.elbowR -= 23 * stretch - 20 * sleep;
                d.tailBase += 9 * sleep;
                d.tailMid *= 1 - sleep; d.tailTip *= 1 - sleep;
                flap += 19 * stretch - 20 * sleep;
                break;
            }
            case Act.roll:
                d.armL -= 16 * p.tuck; d.armR += 16 * p.tuck;
                flap -= 17 * p.tuck;
                break;
            case Act.fall:
            {
                float down = smooth((t - 0.73f) / 0.24f) * (1 - smooth((t - 2.12f) / 0.48f));
                d.spin += (a.spin * (180 / PI) + 65 * down) * (side < 0 ? -1 : 1);
                d.lift += 33 * sin(PI * clamp01(t / 0.8f));
                d.tilt += 7 * sin(t * 12) * down;
                d.mouth = 0.7f * down;
                flap -= 21 * down;
                break;
            }
            case Act.meow: case Act.purr:
            {
                float joy = a.act == Act.meow ? d.mouth : smooth(t / 0.18f) * (1 - smooth((t - 1.65f) / 0.35f));
                d.tilt += 6 * joy * sin(time * 8);
                d.armL += 34 * joy; d.armR -= 34 * joy;
                d.elbowL += 24 * joy; d.elbowR -= 24 * joy;
                flap += joy * (8 + 10 * sin(time * 14));
                break;
            }
            case Act.play:
            {
                // Project the same moving target as Toys.Draw, including side-to-side throws.
                V3 toy = a.toy.At(a.toyTime).p;
                d.turn = (toy.x * side - toy.y * sin(a.heading)) / 34;
                d.nod += clamp((42 - toy.z) * 0.32f, -6, 13);
                float reach = clamp((max(p.fl.z, p.fr.z) - 5) * 1.8f, -16, 78);
                float both = clamp((min(p.fl.z, p.fr.z) - 5) * 1.8f, -16, 78);
                float right = smooth(0.5f + d.turn * 2);
                d.armL += reach + (both - reach) * right;
                d.armR -= both + (reach - both) * right;
                flap += d.lift * 0.35f;
                break;
            }
        }
        d.wingL = flap + bank * 6;
        d.wingR = -flap + bank * 6;
        d.turn = clamp(d.turn, -1, 1);
        d.squat = clamp01(d.squat);
        d.lift = clamp(d.lift, 0, 90);
        return d;
    }
}

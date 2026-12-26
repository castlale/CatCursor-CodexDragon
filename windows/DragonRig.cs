using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// The dragon is a separate, front-facing biped. Bind-space coordinates have
// their origin at the upper left. Only the final mapping inverts the Y axis.
static class DragonRig
{
    const float Unit = 0.20f, Center = 208, Sole = 484;
    struct Bone
    {
        public float x, y, angle;
        public PointF At(float u, float v)
        {
            double r = angle * Math.PI / 180;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new PointF(x + u*c - v*s, y + u*s + v*c);
        }
        public Bone Joint(float u, float v, float delta, float dx = 0, float dy = 0)
        {
            var target = At(u+dx, v+dy);
            var b = new Bone { angle = angle + delta };
            var pivot = b.At(u, v);
            b.x = target.X-pivot.X; b.y = target.Y-pivot.Y;
            return b;
        }
        public V2 Canvas(float u, float v)
        {
            var p = At(u,v);
            return new V2(Rig.OriginX + (p.X-Center)*Unit, Rig.OriginY + (Sole-p.Y)*Unit);
        }
    }

    // Independent limb chains in bind space. The same pivots drive the
    // drawings, effect anchors and the Studio skeleton overlay.
    struct Limb
    {
        public Bone upper, lower;
        public V2 root, joint, tip;
        public Limb(Bone parent, float angle, float bend, int x, int y, int ex, int ey, int tx, int ty)
        {
            upper = parent.Joint(x,y,angle); lower = upper.Joint(ex,ey,bend);
            root = parent.Canvas(x,y); joint = upper.Canvas(ex,ey); tip = lower.Canvas(tx,ty);
        }
    }
    sealed class Frame
    {
        public DragonMotion d;
        public Bone body, head, fringe, locks, wingL, wingR, tail1, tail2, tail3, dress;
        public Limb armL, armR, legL, legR;
        public Frame(Animator a)
        {
            d = DragonMotion.Sample(a);
            var root = new Bone { y = -d.lift }.Joint(208,250,d.spin);
            body = root.Joint(208,380,d.lean,0,60*d.squat);
            head = body.Joint(207,249,d.tilt,8*d.turn,d.nod);
            fringe = head.Joint(208,171,0,17*d.turn);
            locks = head.Joint(208,189,d.hair-d.tilt*0.48f);
            dress = body.Joint(208,328,d.hair*0.36f);
            wingL = body.Joint(146,302,d.wingL);
            wingR = body.Joint(270,302,d.wingR);
            tail1 = body.Joint(177,364,d.tailBase+12*d.squat);
            tail2 = tail1.Joint(102,411,d.tailMid);
            tail3 = tail2.Joint(46,420,d.tailTip);
            armL = new Limb(body,d.armL,d.elbowL,163,279,137,315,108,351);
            armR = new Limb(body,d.armR,d.elbowR,253,279,279,315,308,351);
            legL = new Limb(body,d.legL+32*d.squat,d.kneeL+16*d.squat,182,358,178,415,171,463);
            legR = new Limb(body,d.legR-32*d.squat,d.kneeR-16*d.squat,234,358,238,415,245,463);
        }
        public RigFrame Anchors(Act act, bool skeleton)
        {
            var f = new RigFrame { head = head.Canvas(208,168), earTop = head.Canvas(211,15),
                paw = act==Act.rightPaw ? armR.tip : armL.tip };
            if (!skeleton) return f;
            foreach (var l in new[] { armL, armR, legL, legR })
                f.bones.Add(new[] { l.root, l.joint, l.tip });
            f.bones.Add(new[] { tail1.Canvas(177,364),tail2.Canvas(102,411),tail3.Canvas(46,420),tail3.Canvas(12,373) });
            f.bones.Add(new[] { body.Canvas(208,366), body.Canvas(208,301), head.Canvas(207,249),
                                  f.head, head.Canvas(208,56) });
            f.bones.Add(new[] { wingL.Canvas(146,302),wingL.Canvas(76,264),wingL.Canvas(13,299) });
            f.bones.Add(new[] { wingR.Canvas(270,302),wingR.Canvas(340,264),wingR.Canvas(403,299) });
            f.bones.Add(new[] { armL.root,body.Canvas(208,301),armR.root });
            f.bones.Add(new[] { legL.root,body.Canvas(208,366),legR.root });
            return f;
        }
    }

    public static void Draw(Surface target, Animator a, Style s, float scale, float ox, float oy, bool bones, float shadow=1)
    {
        target.Clear();
        var f = new Frame(a);
        using (var g = Graphics.FromImage(target.bmp))
        {
            Effects.Setup(g, target.h, scale, ox, oy);
            if (shadow > 0)
            {
                float fade = 1 - f.d.lift/150f;
                using (var b = new SolidBrush(Color.FromArgb((int)(36*fade*shadow),28,18,49)))
                    g.FillEllipse(b,120-29*fade,53,58*fade,9);
            }
            var saved = g.Save();
            g.TranslateTransform(Rig.OriginX, Rig.OriginY);
            g.ScaleTransform(Unit,-Unit);
            g.TranslateTransform(-Center,-Sole);
            using (var art = new DragonArt(g,s))
            {
                void Place(Bone b, bool right=false) => art.Place(b.x,b.y,b.angle,right);
                void Paint()
                {
                    Place(f.tail1); art.TailBase();
                    Place(f.tail2); art.TailMid();
                    Place(f.tail3); art.TailTip();
                    Place(f.locks); art.Hair();
                    Place(f.wingL); art.Wing(); Place(f.wingR,true); art.Wing();
                    Place(f.dress); art.Train();
                    Place(f.legL.upper); art.Thigh(); Place(f.legR.upper,true); art.Thigh();
                    Place(f.legL.lower); art.Boot(); Place(f.legR.lower,true); art.Boot();
                    Place(f.body); art.Bodice();
                    Place(f.dress); art.Skirt();
                    Place(f.armL.upper); art.Shoulder(); Place(f.armR.upper,true); art.Shoulder();
                    Place(f.head); art.Face();
                    Place(f.fringe); art.Bangs();
                    Place(f.armL.lower); art.Sleeve(); Place(f.armR.lower,true); art.Sleeve();
                }
                if (s.outlineWidth > 0) { art.border=true; Paint(); }
                art.border=false; Paint();
                Place(f.fringe);
                art.Expression(a.eyes, f.d.open, f.d.mouth);
                Place(f.head); art.Hairpin(f.d.hair - f.d.tilt + 4);
            }
            g.Restore(saved);
            if (bones || Effects.Active(a)) Effects.Draw(g,a,f.Anchors(a.act,bones),s,bones);
        }
    }
}

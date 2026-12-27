using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// Each tool has its own hotspot. The paper moves aside to leave the precise point visible.
static class DragonTicket
{
    static readonly Color Ink = Color.FromArgb(53, 40, 78);

    internal static Point Draw(Bitmap image, double scale, uint id)
    {
        float z = (float)Math.Min(scale, image.Width / 32.0);
        int Pixel(int value) => (int)Math.Round(value * z);
        using (var g = Graphics.FromImage(image))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(z, z);
            switch (id)
            {
                case 32513: // I-beam
                    Paper(g, 10, 0, .70f);
                    using (var beam = new GraphicsPath())
                    {
                        beam.AddLine(6, 6, 6, 26);
                        beam.StartFigure();
                        beam.AddBezier(2.5f, 5, 5, 5, 6, 5.5f, 6, 7);
                        beam.AddBezier(6, 7, 6, 5.5f, 7, 5, 9.5f, 5);
                        beam.StartFigure();
                        beam.AddBezier(2.5f, 27, 5, 27, 6, 26.5f, 6, 25);
                        beam.AddBezier(6, 25, 6, 26.5f, 7, 27, 9.5f, 27);
                        Stroke(g, beam);
                    }
                    return new Point(Pixel(6), Pixel(16));
                case 32649: // Link
                    Paper(g, 11, 0, .67f);
                    Hand(g);
                    return new Point(Pixel(8), Pixel(3));
                case 32642:
                    Paper(g, 12, 0, .63f);
                    Resize(g, 11, 20, 45);
                    return new Point(Pixel(11), Pixel(20));
                case 32643:
                    Paper(g, 1, 0, .63f);
                    Resize(g, 20, 20, -45);
                    return new Point(Pixel(20), Pixel(20));
                case 32644:
                    Paper(g, 6, 0, .67f);
                    Resize(g, 16, 23, 0);
                    return new Point(Pixel(16), Pixel(23));
                case 32645:
                    Paper(g, 11, 1, .66f);
                    Resize(g, 7, 16, 90);
                    return new Point(Pixel(7), Pixel(16));
                default:
                    int hot = Pixel(3);
                    Paper(g, hot / z - 3, hot / z - 3, 1);
                    return new Point(hot, hot);
            }
        }
    }

    static void Stroke(Graphics g, GraphicsPath shape)
    {
        using (var pen = new Pen(Color.White, 4.5f) { StartCap = LineCap.Round,
            EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            g.DrawPath(pen, shape);
            pen.Width = 2.2f;
            pen.Color = Ink;
            g.DrawPath(pen, shape);
        }
    }

    static void Resize(Graphics g, float x, float y, float angle)
    {
        g.TranslateTransform(x, y);
        g.RotateTransform(angle);
        using (var arrows = new GraphicsPath())
        {
            arrows.AddLine(-11, 0, 11, 0);
            foreach (var sign in new[] { -1, 1 })
            {
                arrows.StartFigure();
                arrows.AddLine(sign * 6, -4.5f, sign * 11, 0);
                arrows.AddLine(sign * 11, 0, sign * 6, 4.5f);
            }
            Stroke(g, arrows);
        }
    }

    static void Hand(Graphics g)
    {
        using (var hand = new GraphicsPath())
        using (var outline = new Pen(Color.White, 3.8f) { LineJoin = LineJoin.Round })
        using (var pen = new Pen(Ink, 1.8f) { LineJoin = LineJoin.Round, EndCap = LineCap.Round })
        {
            hand.AddLine(6, 16, 6, 5);
            hand.AddBezier(6, 5, 6, 2, 10, 2, 10, 5);
            hand.AddLine(10, 5, 10, 12);
            hand.AddBezier(10, 12, 11, 10, 14, 11, 14, 13);
            hand.AddBezier(14, 13, 15, 11, 18, 12, 18, 14);
            hand.AddBezier(18, 14, 20, 13, 22, 14, 22, 16);
            hand.AddBezier(22, 16, 22, 24, 20, 23, 20, 28);
            hand.AddLine(20, 28, 9, 28);
            hand.AddBezier(9, 28, 9, 24, 2, 19, 2, 16);
            hand.AddBezier(2, 16, 2, 14, 4, 14, 6, 16);
            hand.CloseFigure();
            g.DrawPath(outline, hand);
            g.FillPath(Brushes.White, hand);
            g.DrawPath(pen, hand);
            g.DrawLine(pen, 10, 12, 10, 15);
            g.DrawLine(pen, 14, 13, 14, 16);
            g.DrawLine(pen, 18, 14, 18, 17);
        }
    }

    static void Paper(Graphics g, float x, float y, float size)
    {
        var original = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(size, size);
        using (var edge = new GraphicsPath())
        using (var keyline = new Pen(Color.White, 4.1f) { LineJoin = LineJoin.Round })
        using (var border = new Pen(Ink, 1.85f) { LineJoin = LineJoin.Round })
        using (var paper = new LinearGradientBrush(new PointF(14, 4), new PointF(11, 21),
            Color.FromArgb(255, 249, 199), Color.FromArgb(255, 182, 65)))
        using (var stamp = new SolidBrush(Ink))
        using (var stub = new SolidBrush(Color.FromArgb(193, 170, 255)))
        using (var arrow = new Pen(Ink, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            edge.AddLine(3, 3, 24, 7);
            edge.AddLine(24, 7, 25.4f, 12.6f);
            edge.AddBezier(25.4f, 12.6f, 21.9f, 12, 23.1f, 17, 26.6f, 17.4f);
            edge.AddLine(26.6f, 17.4f, 28, 23);
            edge.AddLine(28, 23, 7, 19);
            edge.AddLine(7, 19, 5.6f, 13.4f);
            edge.AddBezier(5.6f, 13.4f, 9.1f, 14, 7.9f, 9, 4.4f, 8.6f);
            edge.CloseFigure();

            g.DrawPath(keyline, edge);
            g.FillPath(paper, edge);
            var state = g.Save();
            g.SetClip(edge);
            g.FillPolygon(stub, new[] { new PointF(18, 6), new PointF(24, 7),
                new PointF(28, 23), new PointF(22, 22) });
            g.Restore(state);
            g.DrawPath(border, edge);
            for (int i = 0; i < 3; i++) g.FillEllipse(stamp, 18.1f + i, 9 + 4 * i, 1.8f, 2.1f);

            g.DrawArc(arrow, 9.5f, 8.4f, 7.6f, 7.6f, 150, -260);
            g.FillPolygon(stamp, new[] { new PointF(8.3f, 9.6f), new PointF(12.6f, 6),
                new PointF(13.1f, 11.5f) });
        }
        g.Restore(original);
    }
}

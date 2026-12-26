using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// The sharp paper corner stays at the click point, inside the white keyline.
static class DragonTicket
{
    internal static int Draw(Bitmap image, double scale)
    {
        float z = (float)Math.Min(scale, image.Width / 32.0);
        int hot = (int)Math.Round(3 * z);
        Color ink = Color.FromArgb(53, 40, 78);
        using (var g = Graphics.FromImage(image))
        using (var edge = new GraphicsPath())
        using (var keyline = new Pen(Color.White, 4.1f) { LineJoin = LineJoin.Round })
        using (var border = new Pen(ink, 1.85f) { LineJoin = LineJoin.Round })
        using (var paper = new LinearGradientBrush(new PointF(14, 4), new PointF(11, 21),
            Color.FromArgb(255, 249, 199), Color.FromArgb(255, 182, 65)))
        using (var stamp = new SolidBrush(ink))
        using (var stub = new SolidBrush(Color.FromArgb(193, 170, 255)))
        using (var arrow = new Pen(ink, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(hot - 3 * z, hot - 3 * z);
            g.ScaleTransform(z, z);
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
        return hot;
    }
}

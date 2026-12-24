using System;
using System.Drawing;
using System.Drawing.Drawing2D;

public sealed class MoyuPlugin : IMoyuApp
{
    public IMiniGame Create(Action back, bool testing, string appDirectory, string dataDirectory)
    {
        return new PinballWindow(back, testing);
    }

    internal static void DrawIcon(Graphics graphics)
    {
        DrawOrbitIcon(graphics);
    }

    static void DrawOrbitIcon(Graphics g)
    {
        using (var path = Ui.Round(new Rectangle(0, 0, 60, 60), 15))
        using (var brush = new LinearGradientBrush(new Point(0, 0), new Point(0, 61),
            Color.FromArgb(75, 51, 168), Color.FromArgb(13, 22, 56)))
            g.FillPath(brush, path);
        g.FillEllipse(Brushes.White, 12, 14, 3, 3);
        g.FillEllipse(Brushes.Aqua, 43, 41, 3, 3);
        var state = g.Save();
        g.TranslateTransform(30, 30);
        g.RotateTransform(-32);
        using (var pen = new Pen(Color.FromArgb(255, 155, 53), 3))
        {
            g.DrawEllipse(pen, -26, -8, 52, 16);
            PinArt.Sphere(g, 0, 0, 16);
            g.DrawArc(pen, -26, -8, 52, 16, 0, 180);
        }
        g.Restore(state);
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

static class PluginIcon
{
    public static int Main(string[] args)
    {
        try
        {
            SaveIcon(args[0], args[1]);
            return 0;
        }
        catch (Exception exception)
        {
            for (var cause = exception; cause != null; cause = cause.InnerException)
                Console.Error.WriteLine(cause.GetType().Name + ": " + cause.Message);
            return 1;
        }
    }

    static void SaveIcon(string assemblyPath, string outputPath)
    {
        var assembly = Assembly.LoadFrom(Path.GetFullPath(assemblyPath));
        var plugin = assembly.GetType("MoyuPlugin", true);
        var method = plugin.GetMethod("DrawIcon", BindingFlags.NonPublic | BindingFlags.Static);
        var draw = (Action<Graphics>)Delegate.CreateDelegate(typeof(Action<Graphics>), method);

        using (var bitmap = new Bitmap(180, 180, PixelFormat.Format32bppArgb))
        {
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform(3, 3);
                draw(graphics);
            }
            bitmap.Save(outputPath, ImageFormat.Png);
        }
    }
}

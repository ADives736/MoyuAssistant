using System;
using System.Drawing;

public sealed class MoyuPlugin : IMoyuApp
{
    public IMiniGame Create(Action back, bool testing, string appDirectory, string dataDirectory)
    {
        return new MinesWindow(back, testing);
    }

    internal static void DrawIcon(Graphics graphics)
    {
        MinesWindow.GameIcon(graphics);
    }
}

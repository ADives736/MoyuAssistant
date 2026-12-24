using System;
using System.Windows.Forms;

public interface IMiniGame
{
    bool Visible { get; }
    FormWindowState WindowState { get; }
    void Reveal();
    void Conceal();
}

public interface IMoyuApp
{
    IMiniGame Create(Action back, bool testing, string appDirectory, string dataDirectory);
}

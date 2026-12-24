using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class ReversiWindow : GameWindow, IMiniGame
{
    const int W = 916, H = 684, X0 = 46, Y0 = 46, Cell = 74, PlaceMs = 90, FlipMs = 240, WaveMs = 32;
    const int None = -1, Back = -2, Undo = -3, Hint = -4, New = -5, Cancel = -6, Start = -7,
        PlayBlack = -8, PlayWhite = -9, Easy = -12;
    static readonly string[] Levels = { "入门", "进阶", "高手" };
    readonly Action leave;
    readonly bool testing;
    readonly System.Windows.Forms.Timer frames = new System.Windows.Forms.Timer { Interval = 16 };
    readonly Stopwatch motion = new Stopwatch();
    ReversiMatch game = new ReversiMatch();
    CancellationTokenSource search;
    bool playerBlack = true, pickBlack = true, setup;
    int level = 1, pickLevel = 1, hot = None, down = None, scroll, animMs = PlaceMs + FlipMs;
    int advice = None;
    string notice;

    float Zoom { get { return Math.Min(ClientSize.Width / (float)W, ClientSize.Height / (float)H); } }
    bool MyTurn { get { return game.BlackTurn == playerBlack && !game.Over; } }
    bool CanUndo { get { return game.CanUndo(playerBlack); } }
    bool InView { get { return Visible && WindowState != FormWindowState.Minimized && !setup && !IsDisposed; } }
    const int HistoryRows = 7;
    int MaxScroll { get { return Math.Max(0, (game.Steps.Count + 1) / 2 - HistoryRows); } }

    public ReversiWindow(Action back, bool test)
    {
        leave = back;
        testing = test;
        Text = "黑白棋    ·    迷你游戏";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = KeyPreview = true;
        var area = Screen.PrimaryScreen.WorkingArea;
        float scale = Math.Min(Ui.Dpi, Math.Min((area.Height - Ui.Px(64)) / (float)H, (area.Width - 32f) / W));
        ClientSize = new Size((int)Math.Round(W * scale), (int)Math.Round(H * scale));
        if (test) { Opacity = 0; ShowInTaskbar = false; }
        frames.Tick += delegate
        {
            if (motion.ElapsedMilliseconds >= animMs) EndMotion();
            Invalidate();
        };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) SuspendPlay(); else ResumePlay(); };
        FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; leave(); } };
    }

    public void Reveal()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        if (!testing) Activate();
        ResumePlay();
        Invalidate();
    }

    public void Conceal() { SuspendPlay(); Hide(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed) { StopSearch(); frames.Dispose(); }
        base.Dispose(disposing);
    }

    void EndMotion() { frames.Stop(); motion.Reset(); }
    void SuspendPlay() { down = hot = None; StopSearch(); EndMotion(); }

    void ResumePlay()
    {
        if (InView && !MyTurn && !game.Over && search == null) Think(false);
    }

    void StopSearch()
    {
        var previous = search;
        search = null;
        if (previous != null) previous.Cancel();
    }

    // Only commit a result if the same request still owns this position.
    async void Think(bool hint)
    {
        var work = new CancellationTokenSource();
        search = work;
        var token = work.Token;
        ulong black = game.Black, white = game.White;
        bool blackTurn = game.BlackTurn;
        int strength = hint ? 1 : level;
        var elapsed = Stopwatch.StartNew();
        try
        {
            int sq = await Task.Run(() => ReversiAI.Choose(black, white, blackTurn, strength, token), token);
            int wait = (testing ? 25 : hint ? 120 : 380) - (int)elapsed.ElapsedMilliseconds;
            if (wait > 0) await Task.Delay(wait, token);
            if (work != search || !InView) return;
            search = null;
            if (sq < 0) return;
            if (hint) { advice = sq; Invalidate(); }
            else Commit(sq);
        }
        catch (OperationCanceledException)
        {
            // Hiding, undoing and starting a new round all cancel the old position.
        }
        finally
        {
            if (work == search) search = null;
            work.Dispose();
        }
    }

    void ClearNotes() { advice = None; notice = null; }

    void Commit(int sq)
    {
        if (!game.Play(sq)) return;
        ClearNotes();
        scroll = 0;
        var last = game.Steps[game.Steps.Count - 1];
        int far = 1;
        for (ulong f = last.Flips; f != 0; f &= f - 1)
        {
            int s = ReversiRules.BitIndex(f & (~f + 1));
            far = Math.Max(far, Math.Max(Math.Abs(s % 8 - sq % 8), Math.Abs(s / 8 - sq / 8)));
        }
        animMs = PlaceMs + (far - 1) * WaveMs + FlipMs;
        motion.Restart();
        frames.Start();
        ResumePlay();
        Invalidate();
    }

    void Pick(int sq)
    {
        if (!MyTurn) return;
        StopSearch();
        EndMotion();
        ClearNotes();
        if (game.Allows(sq)) Commit(sq);
        else notice = "请选择有提示的空位落子";
    }

    void Act(int id)
    {
        if (id == None) return;
        if (setup)
        {
            if (id == Cancel) { setup = false; ResumePlay(); }
            else if (id == PlayBlack || id == PlayWhite) pickBlack = id == PlayBlack;
            else if (id >= Easy && id < Easy + 3) pickLevel = id - Easy;
            else if (id == Start)
            {
                setup = false;
                game = new ReversiMatch();
                level = pickLevel;
                playerBlack = pickBlack;
                ClearNotes();
                scroll = 0;
                ResumePlay();
            }
        }
        else if (id == Back) { SuspendPlay(); leave(); return; }
        else if (id == New)
        {
            SuspendPlay();
            pickBlack = playerBlack;
            pickLevel = level;
            setup = true;
        }
        else if (id == Undo && CanUndo)
        {
            StopSearch();
            EndMotion();
            ClearNotes();
            game.UndoTurn(playerBlack);
            scroll = 0;
        }
        else if (id == Hint && MyTurn && search == null)
        {
            EndMotion();
            ClearNotes();
            Think(true);
        }
        else if (id >= 0) Pick(id);
        Invalidate();
    }

    Point Center(int sq)
    {
        return new Point(X0 + sq % 8 * Cell + Cell / 2, Y0 + sq / 8 * Cell + Cell / 2);
    }

    Rectangle Box(int id)
    {
        switch (id)
        {
            case Back: return new Rectangle(690, 18, 116, 40);
            case Undo: return new Rectangle(690, 546, 100, 44);
            case Hint: return new Rectangle(802, 546, 100, 44);
            case New: return new Rectangle(690, 602, 212, 46);
            case PlayBlack: return new Rectangle(272, 246, 180, 44);
            case PlayWhite: return new Rectangle(464, 246, 180, 44);
            case Cancel: return new Rectangle(272, 490, 180, 46);
            case Start: return new Rectangle(464, 490, 180, 46);
            default: return new Rectangle(272 + (id - Easy) * 132, 356, 120, 44);
        }
    }

    bool EnabledButton(int id) { return id == Hint ? MyTurn && search == null : id != Undo || CanUndo; }

    int Hit(Point location)
    {
        var p = new Point((int)(location.X / Zoom), (int)(location.Y / Zoom));
        for (int id = setup ? Cancel : Back; id >= (setup ? Easy : New); id--)
            if (Box(id).Contains(p) && EnabledButton(id)) return id;
        if (setup || !MyTurn) return None;
        if (p.X < X0 || p.Y < Y0 || p.X >= X0 + 8 * Cell || p.Y >= Y0 + 8 * Cell) return None;
        return (p.Y - Y0) / Cell * 8 + (p.X - X0) / Cell;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right && !setup) { ClearNotes(); }
        down = e.Button == MouseButtons.Left ? Hit(e.Location) : None;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int id = down, target = Hit(e.Location);
        down = None;
        if (e.Button == MouseButtons.Left && id != None && target == id) Act(id);
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && down != None) { down = None; Invalidate(); }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int id = Hit(e.Location);
        if (id == hot) return;
        hot = id;
        Cursor = hot == None || hot >= 0 && !game.Allows(hot) ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = None; Invalidate(); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (setup) return;
        scroll = Math.Max(0, Math.Min(MaxScroll, scroll + Math.Sign(e.Delta)));
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        int id = key == Keys.Escape ? (setup ? Cancel : Back) : key == Keys.Enter && setup ? Start :
            key == Keys.F2 ? New : key == Keys.H ? Hint : key == Keys.U || key == (Keys.Control | Keys.Z) ? Undo : None;
        if (id == None) return base.ProcessCmdKey(ref msg, key);
        if ((msg.LParam.ToInt64() & 0x40000000L) == 0) Act(id);
        return true;
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public sealed class MoyuPlugin : IMoyuApp {
    public IMiniGame Create(Action back, bool testing, string appDirectory, string dataDirectory) {
        return new StopwatchWindow(back, testing);
    }
}

sealed class StopwatchWindow : Form, IMiniGame {
    static readonly Color Paper = Color.FromArgb(244, 249, 247);
    static readonly Color Ink = Color.FromArgb(17, 61, 62);
    static readonly Color Muted = Color.FromArgb(92, 119, 119);
    static readonly Color Green = Color.FromArgb(7, 126, 109);
    static readonly Color Pale = Color.FromArgb(232, 245, 240);
    static readonly Color Line = Color.FromArgb(224, 235, 230);

    readonly Action back;
    readonly Stopwatch elapsed = new Stopwatch();
    readonly Timer refreshTimer;
    readonly List<Lap> laps = new List<Lap>();
    readonly FacePanel face;
    readonly ListBox lapList;
    readonly Label lapEmpty;
    readonly Label lapSummary;
    readonly ActionButton startButton;
    readonly ActionButton lapButton;
    readonly ActionButton resetButton;
    bool returning;

    sealed class Lap {
        public readonly int Number;
        public readonly long TotalMilliseconds;
        public readonly long SplitMilliseconds;
        public Lap(int number, long totalMilliseconds, long splitMilliseconds) {
            Number = number;
            TotalMilliseconds = totalMilliseconds;
            SplitMilliseconds = splitMilliseconds;
        }
    }

    public StopwatchWindow(Action onBack, bool testing) {
        back = onBack;
        Text = "秒表";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(420, 690);
        BackColor = Paper;
        Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular);
        KeyPreview = true;
        if (testing) {
            Opacity = 0;
            ShowInTaskbar = false;
        }

        var returnButton = new ActionButton("← 返回", false);
        returnButton.SetBounds(20, 18, 82, 36);
        returnButton.Click += delegate { GoBack(); };
        Controls.Add(returnButton);

        var title = new Label();
        title.Text = "秒表";
        title.Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
        title.ForeColor = Ink;
        title.TextAlign = ContentAlignment.MiddleLeft;
        title.SetBounds(120, 8, 230, 33);
        Controls.Add(title);

        var subtitle = new Label();
        subtitle.Text = "记录每一段专注时光";
        subtitle.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        subtitle.ForeColor = Muted;
        subtitle.TextAlign = ContentAlignment.MiddleLeft;
        subtitle.SetBounds(121, 36, 230, 22);
        Controls.Add(subtitle);

        face = new FacePanel();
        face.SetBounds(20, 75, 380, 266);
        Controls.Add(face);

        startButton = new ActionButton("开始", true);
        startButton.SetBounds(20, 359, 224, 54);
        startButton.Click += delegate { Toggle(); };
        Controls.Add(startButton);

        lapButton = new ActionButton("计次", false);
        lapButton.SetBounds(254, 359, 146, 54);
        lapButton.Enabled = false;
        lapButton.Click += delegate { RecordLap(); };
        Controls.Add(lapButton);

        resetButton = new ActionButton("重置", false);
        resetButton.SetBounds(151, 420, 118, 38);
        resetButton.Click += delegate { ResetClock(); };
        Controls.Add(resetButton);

        var lapCard = new CardPanel();
        lapCard.SetBounds(20, 470, 380, 200);
        Controls.Add(lapCard);

        var lapHeading = new Label();
        lapHeading.Text = "计次记录";
        lapHeading.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
        lapHeading.ForeColor = Ink;
        lapHeading.TextAlign = ContentAlignment.MiddleLeft;
        lapHeading.SetBounds(16, 12, 100, 27);
        lapCard.Controls.Add(lapHeading);

        lapSummary = new Label();
        lapSummary.Text = "暂无记录";
        lapSummary.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
        lapSummary.ForeColor = Muted;
        lapSummary.TextAlign = ContentAlignment.MiddleRight;
        lapSummary.SetBounds(112, 12, 250, 27);
        lapCard.Controls.Add(lapSummary);

        lapList = new ListBox();
        lapList.SetBounds(16, 45, 348, 142);
        lapList.BorderStyle = BorderStyle.None;
        lapList.BackColor = Color.White;
        lapList.ForeColor = Ink;
        lapList.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        lapList.DrawMode = DrawMode.OwnerDrawFixed;
        lapList.ItemHeight = 45;
        lapList.IntegralHeight = false;
        lapList.DrawItem += DrawLap;
        lapCard.Controls.Add(lapList);

        lapEmpty = new Label();
        lapEmpty.Text = "开始计时后，按“计次”记录分段";
        lapEmpty.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        lapEmpty.ForeColor = Muted;
        lapEmpty.TextAlign = ContentAlignment.MiddleCenter;
        lapEmpty.SetBounds(16, 49, 348, 126);
        lapCard.Controls.Add(lapEmpty);
        lapEmpty.BringToFront();

        refreshTimer = new Timer();
        refreshTimer.Interval = 30;
        refreshTimer.Tick += delegate { RefreshDisplay(); };

        FormClosing += HandleClosing;
        KeyDown += HandleKeyDown;
    }

    public void Reveal() {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Show();
        BringToFront();
        Activate();
        refreshTimer.Enabled = elapsed.IsRunning;
        RefreshDisplay();
    }

    public void Conceal() {
        refreshTimer.Stop();
        Hide();
    }
    protected override void Dispose(bool disposing) {
        if (disposing && refreshTimer != null) refreshTimer.Dispose();
        base.Dispose(disposing);
    }

    void HandleClosing(object sender, FormClosingEventArgs e) {
        if (e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        GoBack();
    }

    void HandleKeyDown(object sender, KeyEventArgs e) {
        if (e.KeyCode == Keys.Escape) {
            e.Handled = true;
            GoBack();
        }
    }

    void GoBack() {
        if (returning) return;
        returning = true;
        try {
            if (back != null) back();
            else Conceal();
        } finally {
            returning = false;
        }
    }

    void Toggle() {
        if (elapsed.IsRunning) {
            elapsed.Stop();
            startButton.Text = "继续";
            lapButton.Enabled = false;
        } else {
            elapsed.Start();
            startButton.Text = "暂停";
            lapButton.Enabled = true;
        }
        RefreshDisplay();
    }

    void RecordLap() {
        if (!elapsed.IsRunning) return;
        long total = elapsed.ElapsedMilliseconds;
        long previous = laps.Count == 0 ? 0 : laps[laps.Count - 1].TotalMilliseconds;
        laps.Add(new Lap(laps.Count + 1, total, total - previous));
        RefreshLapList();
        RefreshDisplay();
    }

    void ResetClock() {
        elapsed.Reset();
        laps.Clear();
        startButton.Text = "开始";
        lapButton.Enabled = false;
        RefreshLapList();
        RefreshDisplay();
    }

    void RefreshDisplay() {
        refreshTimer.Enabled = Visible && elapsed.IsRunning;
        face.Elapsed = elapsed.Elapsed;
        face.Running = elapsed.IsRunning;
        face.LapCount = laps.Count;
        face.Invalidate();
        lapButton.Enabled = elapsed.IsRunning;
    }

    void RefreshLapList() {
        lapList.BeginUpdate();
        lapList.Items.Clear();
        for (int i = laps.Count - 1; i >= 0; i--) lapList.Items.Add(laps[i]);
        lapList.EndUpdate();
        lapEmpty.Visible = laps.Count == 0;
        lapList.Visible = laps.Count != 0;
        if (laps.Count == 0) {
            lapSummary.Text = "暂无记录";
        } else {
            long best = long.MaxValue;
            for (int i = 0; i < laps.Count; i++) if (laps[i].SplitMilliseconds < best) best = laps[i].SplitMilliseconds;
            lapSummary.Text = laps.Count.ToString("00") + " 圈  ·  最快 " + Format(best);
        }
    }

    void DrawLap(object sender, DrawItemEventArgs e) {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= lapList.Items.Count) return;
        Lap lap = (Lap)lapList.Items[e.Index];
        Graphics g = e.Graphics;
        int y = e.Bounds.Y;
        using (var numberBrush = new SolidBrush(Green))
            g.FillEllipse(numberBrush, e.Bounds.X + 5, y + 11, 23, 23);
        using (var numberFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            TextRenderer.DrawText(g, lap.Number.ToString("00"), numberFont,
                new Rectangle(e.Bounds.X + 5, y + 11, 23, 23), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "圈 " + lap.Number.ToString("00"), Font,
            new Rectangle(e.Bounds.X + 38, y + 3, 95, 20), Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (var detailFont = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular))
            TextRenderer.DrawText(g, "累计 " + Format(lap.TotalMilliseconds), detailFont,
                new Rectangle(e.Bounds.X + 38, y + 22, 150, 18), Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (var splitFont = new Font("Segoe UI", 10f, FontStyle.Bold))
            TextRenderer.DrawText(g, Format(lap.SplitMilliseconds), splitFont,
                new Rectangle(e.Bounds.Right - 125, y + 5, 116, 34), Ink,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (e.Index < lapList.Items.Count - 1) {
            using (var pen = new Pen(Line)) g.DrawLine(pen, e.Bounds.X + 38, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);
        }
        e.DrawFocusRectangle();
    }

    static string Format(TimeSpan time) {
        long totalCentiseconds = Math.Max(0, (long)(time.TotalMilliseconds / 10.0));
        long hundredths = totalCentiseconds % 100;
        long totalSeconds = totalCentiseconds / 100;
        long seconds = totalSeconds % 60;
        long totalMinutes = totalSeconds / 60;
        if (totalMinutes >= 60) {
            long hours = totalMinutes / 60;
            long minutes = totalMinutes % 60;
            return hours.ToString("00") + ":" + minutes.ToString("00") + ":" + seconds.ToString("00") + "." + hundredths.ToString("00");
        }
        return totalMinutes.ToString("00") + ":" + seconds.ToString("00") + "." + hundredths.ToString("00");
    }

    static string Format(long milliseconds) { return Format(TimeSpan.FromMilliseconds(milliseconds)); }

    sealed class CardPanel : Panel {
        public CardPanel() {
            BackColor = Color.White;
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 18))
            using (var brush = new SolidBrush(Color.White)) e.Graphics.FillPath(brush, path);
            base.OnPaint(e);
        }
    }

    sealed class FacePanel : Panel {
        static readonly Font StateFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        static readonly Font CountFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        public TimeSpan Elapsed;
        public bool Running;
        public int LapCount;
        public FacePanel() { BackColor = Color.White; DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 22))
            using (var brush = new SolidBrush(Color.White)) g.FillPath(brush, path);

            const int diameter = 182;
            int x = (Width - diameter) / 2;
            int y = 18;
            using (var track = new Pen(Pale, 9f)) {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                g.DrawArc(track, x, y, diameter, diameter, -90, 359.8f);
            }
            float progress = (float)((Elapsed.TotalMilliseconds % 60000.0) / 60000.0);
            if (progress > 0.002f) {
                using (var arc = new Pen(Green, 9f)) {
                    arc.StartCap = LineCap.Round;
                    arc.EndCap = LineCap.Round;
                    g.DrawArc(arc, x, y, diameter, diameter, -90f, Math.Max(2f, 359.8f * progress));
                }
            }
            string time = Format(Elapsed);
            using (var timeFont = new Font("Segoe UI", time.Length > 8 ? 24f : 34f, FontStyle.Regular, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, time, timeFont, new Rectangle(23, 78, Width - 46, 56), Ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            string state = Running ? "正在计时" : Elapsed.TotalMilliseconds > 0 ? "已暂停" : "准备就绪";
            Color stateColor = Running ? Green : Muted;
            TextRenderer.DrawText(g, state, StateFont,
                new Rectangle(25, 137, Width - 50, 22), stateColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "已记录 " + LapCount.ToString("00") + " 圈", CountFont,
                new Rectangle(24, 224, Width - 48, 22), Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    sealed class ActionButton : Button {
        bool hover;
        readonly bool primary;
        public ActionButton(string text, bool isPrimary) {
            Text = text;
            primary = isPrimary;
            Font = new Font("Microsoft YaHei UI", 10.5f, isPrimary ? FontStyle.Bold : FontStyle.Regular);
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent.BackColor);
            Rectangle box = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = primary ? (Enabled ? hover ? Color.FromArgb(5, 103, 91) : Green : Color.FromArgb(164, 197, 188))
                : !Enabled ? Color.FromArgb(241, 246, 244) : hover ? Pale : Color.White;
            using (var path = Rounded(box, Math.Min(14, Height / 2)))
            using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
            Color textColor = primary ? Color.White : Enabled ? Green : Muted;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    static GraphicsPath Rounded(Rectangle rectangle, int radius) {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

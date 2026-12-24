using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed partial class ReversiWindow
{
    static Color Hex(int n) { return Color.FromArgb(n >> 16, (n >> 8) & 255, n & 255); }
    static readonly Color Pine = Hex(0x132f2c), Cream = Hex(0xfff2d2), Gold = Hex(0xf1c384), Sage = Hex(0xb2c9ba);

    static void TextAt(Graphics g, string s, float x, float y, float size, Color color, bool bold = false, string face = "Microsoft YaHei UI")
    {
        using (var font = new Font(face, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
        using (var b = new SolidBrush(color)) g.DrawString(s, font, b, x, y, format);
    }

    static void Panel(Graphics g, Rectangle r, int radius, Color color)
    {
        using (var shape = Ui.Round(r, radius)) using (var b = new SolidBrush(color)) g.FillPath(b, shape);
    }

    static float Ease(float p) { float k = 1 - p; return 1 - k * k * k; }

    static void DrawDisc(Graphics g, bool black, float cx, float cy, float r, float sx)
    {
        if (sx < .03f) sx = .03f;
        var state = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(sx, 1);
        using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, -r + 2, -r + 5, 2 * r, 2 * r);
        using (var b = new SolidBrush(black ? Hex(0x000000) : Hex(0x8a978f))) g.FillEllipse(b, -r, -r + 2, 2 * r, 2 * r);
        using (var b = new LinearGradientBrush(new PointF(-r * .6f, -r), new PointF(r * .6f, r),
            black ? Hex(0x56635f) : Hex(0xffffff), black ? Hex(0x0a1311) : Hex(0xbfcac3)))
            g.FillEllipse(b, -r, -r, 2 * r, 2 * r);
        using (var p = new Pen(Color.FromArgb(90, black ? Hex(0x000000) : Hex(0x6f7c75)), 1.2f)) g.DrawEllipse(p, -r, -r, 2 * r, 2 * r);
        using (var b = new SolidBrush(Color.FromArgb(black ? 60 : 140, 255, 255, 255))) g.FillEllipse(b, -r * .55f, -r * .72f, r * .9f, r * .55f);
        g.Restore(state);
    }

    public static void GameIcon(Graphics g)
    {
        using (var p = Ui.Round(new Rectangle(0, 0, 60, 60), 15))
        using (var b = new LinearGradientBrush(new Point(0, 0), new Point(0, 60), Hex(0x24915f), Hex(0x0d4a33)))
            g.FillPath(b, p);
        using (var p = new Pen(Color.FromArgb(120, 6, 40, 28), 1.4f))
        {
            g.DrawLine(p, 30, 5, 30, 55);
            g.DrawLine(p, 5, 30, 55, 30);
        }
        DrawDisc(g, false, 19, 19, 11, 1);
        DrawDisc(g, true, 41, 19, 11, 1);
        DrawDisc(g, true, 19, 41, 11, 1);
        DrawDisc(g, false, 41, 41, 11, 1);
    }

    void DrawBoard(Graphics g)
    {
        Panel(g, new Rectangle(10, 10, 664, 664), 24, Hex(0x3a2412));
        using (var path = Ui.Round(new Rectangle(14, 14, 656, 656), 20))
        using (var fill = new LinearGradientBrush(new Point(14, 14), new Point(670, 670), Hex(0x946134), Hex(0x5a3519)))
        {
            g.FillPath(fill, path);
            var state = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            var rng = new Random(88);
            using (var dark = new Pen(Color.FromArgb(24, 50, 25, 5), 1))
            using (var shine = new Pen(Color.FromArgb(28, 255, 225, 170), 1))
                for (int i = 0; i < 150; i++)
                {
                    int y = rng.Next(14, 670);
                    g.DrawBezier(i % 3 == 0 ? shine : dark, 14, y, 200, y + rng.Next(-9, 9), 420, y + rng.Next(-9, 9), 670, y + rng.Next(-3, 4));
                }
            g.Restore(state);
        }
        var felt = new Rectangle(38, 38, 608, 608);
        using (var path = Ui.Round(felt, 10))
        using (var fill = new LinearGradientBrush(new Point(38, 38), new Point(646, 646), Hex(0x21885c), Hex(0x0f4f37)))
            g.FillPath(fill, path);
        using (var p = new Pen(Hex(0x0a3a28), 1.6f))
        {
            for (int i = 0; i <= 8; i++)
            {
                g.DrawLine(p, X0, Y0 + i * Cell, X0 + 8 * Cell, Y0 + i * Cell);
                g.DrawLine(p, X0 + i * Cell, Y0, X0 + i * Cell, Y0 + 8 * Cell);
            }
        }
        using (var b = new SolidBrush(Hex(0x0a3a28)))
            foreach (int k in new[] { 2, 6 })
                foreach (int m in new[] { 2, 6 })
                    g.FillEllipse(b, X0 + k * Cell - 4, Y0 + m * Cell - 4, 8, 8);
        for (int i = 0; i < 8; i++)
        {
            TextAt(g, ((char)('A' + i)).ToString(), X0 + i * Cell + Cell / 2, 26, 15, Gold, true);
            TextAt(g, (i + 1).ToString(), 26, Y0 + i * Cell + Cell / 2, 15, Gold, true);
        }
    }

    void DrawPosition(Graphics g)
    {
        var last = game.Steps.Count > 0 ? game.Steps[game.Steps.Count - 1] : null;
        bool moving = last != null && motion.IsRunning;
        long t = moving ? motion.ElapsedMilliseconds : 0;
        ulong all = game.Black | game.White;

        if (MyTurn && !setup)
        {
            using (var b = new SolidBrush(Color.FromArgb(120, 255, 242, 210)))
                for (ulong m = game.Legal; m != 0; m &= m - 1)
                {
                    var c = Center(ReversiRules.BitIndex(m & (~m + 1)));
                    g.FillEllipse(b, c.X - 7, c.Y - 7, 14, 14);
                }
        }
        for (int sq = 0; sq < 64; sq++)
        {
            ulong bit = 1UL << sq;
            if ((all & bit) == 0) continue;
            bool black = (game.Black & bit) != 0;
            var c = Center(sq);
            float r = Cell * .41f, sx = 1;
            if (moving)
            {
                if (sq == last.Square)
                    r *= .35f + .65f * Ease(Math.Min(1, t / (float)PlaceMs));
                else if ((last.Flips & bit) != 0)
                {
                    int dist = Math.Max(Math.Abs(sq % 8 - last.Square % 8), Math.Abs(sq / 8 - last.Square / 8));
                    float u = (t - PlaceMs - (dist - 1) * WaveMs) / (float)FlipMs;
                    u = Math.Max(0, Math.Min(1, u));
                    if (u <= 0) black = !black;
                    else
                    {
                        sx = (float)Math.Abs(Math.Cos(u * Math.PI));
                        if (u < .5f) black = !black;
                    }
                }
            }
            DrawDisc(g, black, c.X, c.Y, r, sx);
        }
        if (last != null && !moving)
        {
            var c = Center(last.Square);
            using (var b = new SolidBrush(Hex(0xf2a93a))) g.FillEllipse(b, c.X - 5, c.Y - 5, 10, 10);
            using (var p = new Pen(Color.FromArgb(150, 90, 50, 0), 1.2f)) g.DrawEllipse(p, c.X - 5, c.Y - 5, 10, 10);
        }
        if (hot >= 0 && MyTurn && !setup && game.Allows(hot))
        {
            var c = Center(hot);
            using (var b = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
                g.FillRectangle(b, c.X - Cell / 2 + 1, c.Y - Cell / 2 + 1, Cell - 2, Cell - 2);
            using (var b = new SolidBrush(playerBlack ? Color.FromArgb(120, 20, 30, 28) : Color.FromArgb(150, 255, 255, 255)))
                g.FillEllipse(b, c.X - Cell * .4f, c.Y - Cell * .4f, Cell * .8f, Cell * .8f);
            ulong flips = game.FlipsAt(hot);
            using (var p = new Pen(Color.FromArgb(215, Gold), 3))
                for (ulong f = flips; f != 0; f &= f - 1)
                {
                    var d = Center(ReversiRules.BitIndex(f & (~f + 1)));
                    float rr = Cell * .41f + 3;
                    g.DrawEllipse(p, d.X - rr, d.Y - rr, rr * 2, rr * 2);
                }
            var badge = new Rectangle(c.X + 4, c.Y - 36, 34, 20);
            Panel(g, badge, 10, Pine);
            TextAt(g, "+" + ReversiRules.PopCount(flips), badge.X + 17, badge.Y + 10, 13, Cream, true);
        }
        if (advice >= 0 && MyTurn)
        {
            var c = Center(advice);
            using (var p = new Pen(Color.FromArgb(230, Hex(0xffd36b)), 4))
                g.DrawEllipse(p, c.X - Cell * .36f, c.Y - Cell * .36f, Cell * .72f, Cell * .72f);
        }
    }

    void Button(Graphics g, int id, string label, bool active = false)
    {
        var r = Box(id);
        bool enabled = EnabledButton(id), over = hot == id && enabled;
        if (over && down == id) r.Y += 2;
        Color fill = active ? (over ? Cream : Gold) : over ? Hex(0x39645a) : Hex(0x264b44);
        if (id != Back || over) Panel(g, r, 11, fill);
        TextAt(g, label, r.X + r.Width / 2, r.Y + r.Height / 2, 16, active ? Pine : enabled ? Cream : Hex(0x8ba49a), true);
    }

    void ScoreCard(Graphics g)
    {
        Panel(g, new Rectangle(690, 84, 212, 140), 15, Hex(0x0f2524));
        for (int i = 0; i < 2; i++)
        {
            bool black = i == 0;
            int x = 698 + i * 100;
            if (!game.Over && game.BlackTurn == black) Panel(g, new Rectangle(x, 92, 96, 108), 12, Hex(0x244940));
            DrawDisc(g, black, x + 48, 124, 20, 1);
            TextAt(g, (black ? game.BlackCount : game.WhiteCount).ToString(), x + 48, 164, 30, Cream, true, "Segoe UI");
            TextAt(g, (black == playerBlack ? "你 · " : "电脑 · ") + (black ? "黑" : "白"), x + 48, 188, 13, Sage);
        }
        Panel(g, new Rectangle(706, 208, 180, 6), 3, Hex(0xe8efe9));
        int total = game.BlackCount + game.WhiteCount;
        int blackWidth = total == 0 ? 0 : 180 * game.BlackCount / total;
        if (blackWidth > 5) Panel(g, new Rectangle(706, 208, blackWidth, 6), 3, Hex(0x0a1311));
    }

    string Subtitle()
    {
        if (game.Over) return game.BlackCount + " : " + game.WhiteCount + "  可悔棋或开始新一局";
        if (notice != null) return notice;
        if (advice >= 0) return "建议落子 " + ReversiRules.Coord(advice) + "（翻转 " + game.FlipCount(advice) + " 子）";
        if (game.PassedLast)
        {
            var step = game.Steps[game.Steps.Count - 1];
            return step.Black == playerBlack ? "电脑无子可下，停一手" : "你无子可下，已停一手";
        }
        if (!MyTurn) return "请稍候";
        return search != null ? "正在计算提示…" : "移到空位可预览翻转";
    }

    void History(Graphics g)
    {
        Panel(g, new Rectangle(690, 304, 212, 230), 15, Hex(0x0f2524));
        TextAt(g, "棋谱", 718, 326, 15, Sage, true);
        TextAt(g, "共 " + game.Steps.Count + " 手", 858, 326, 13, Sage);
        using (var p = new Pen(Hex(0x31534a))) g.DrawLine(p, 704, 342, 888, 342);
        if (game.Steps.Count == 0) TextAt(g, "黑方先行", 796, 420, 22, Gold, true, "KaiTi");
        int first = MaxScroll - scroll;
        int rows = (game.Steps.Count + 1) / 2;
        for (int i = 0; i < HistoryRows; i++)
        {
            int n = first + i, y = 362 + i * 24;
            if (n >= rows) break;
            if (2 * n + 2 >= game.Steps.Count) Panel(g, new Rectangle(698, y - 11, 196, 23), 7, Hex(0x244940));
            TextAt(g, (n + 1).ToString(), 712, y, 12, Sage);
            for (int k = 0; k < 2; k++)
            {
                int index = 2 * n + k;
                if (index >= game.Steps.Count) break;
                var step = game.Steps[index];
                int x = 748 + k * 82;
                DrawDisc(g, step.Black, x, y, 6, 1);
                TextAt(g, step.Name + (step.OpponentPassed ? "*" : ""), x + 26, y, 14, Cream);
            }
        }
        TextAt(g, "* 表示对方无子可下，停一手", 796, 522, 12, Sage);
    }

    void Sidebar(Graphics g)
    {
        Button(g, Back, "‹  迷你游戏");
        TextAt(g, Levels[level], 862, 38, 15, Gold, true);
        using (var p = new Pen(Hex(0x39564b))) g.DrawLine(p, 690, 70, 902, 70);
        ScoreCard(g);
        string title = game.Over ? game.Result : MyTurn ? "轮到你落子" : "电脑思考中";
        if (!game.Over) DrawDisc(g, game.BlackTurn, 712, 252, 11, 1);
        TextAt(g, title, game.Over ? 796 : 806, 252, game.Over ? 22 : 20, Cream, true);
        TextAt(g, Subtitle(), 796, 282, 13, Sage);
        History(g);
        Button(g, Undo, "悔棋");
        Button(g, Hint, "提示");
        Button(g, New, "新一局  ·  执黑 / 执白", true);
        TextAt(g, playerBlack ? "你执黑先手  ·  电脑执白" : "你执白后手  ·  电脑执黑", 796, 666, 14, Sage);
    }

    void SetupPanel(Graphics g)
    {
        using (var b = new SolidBrush(Color.FromArgb(160, 5, 18, 14))) g.FillRectangle(b, 0, 0, W, H);
        Panel(g, new Rectangle(246, 120, 424, 440), 21, Pine);
        TextAt(g, "新一局", 458, 165, 26, Cream, true);
        TextAt(g, "选择执子方", 458, 222, 15, Sage);
        Button(g, PlayBlack, "执黑先手", pickBlack);
        Button(g, PlayWhite, "执白后手", !pickBlack);
        TextAt(g, "电脑难度", 458, 334, 15, Sage);
        for (int i = 0; i < 3; i++) Button(g, Easy + i, Levels[i], pickLevel == i);
        TextAt(g, "夹住对方棋子即可翻转，无子可下时自动停一手", 458, 438, 14, Cream);
        if (game.Steps.Count != 0) TextAt(g, "开始后将替换当前对局", 458, 462, 13, Sage);
        Button(g, Cancel, "取消");
        Button(g, Start, "开始对局", true);
    }

    protected override void Render(Graphics g)
    {
        g.Clear(Pine);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom, Zoom);
        DrawBoard(g);
        DrawPosition(g);
        Sidebar(g);
        if (setup) SetupPanel(g);
    }
}

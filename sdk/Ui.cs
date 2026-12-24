using System;
using System.Drawing;
using System.Drawing.Drawing2D;

public static class Ui {
    public static Color Green=Color.FromArgb(16,117,101), Ink=Color.FromArgb(29,52,55), Pale=Color.FromArgb(232,245,240);
    public static float Dpi=1;
    public static int Px(int n){return (int)Math.Round(n*Dpi);}
    public static Font Face(float size,bool bold=false){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
    public static GraphicsPath Round(Rectangle r,int radius) {
        var p=new GraphicsPath();int d=2*radius;
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        p.CloseFigure();return p;
    }
    public static void Logo(Graphics g,int x,int y,int size){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/64f,size/64f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Round(new Rectangle(0,0,64,64),18))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(64,64),Color.FromArgb(25,154,129),Color.FromArgb(9,91,83)))g.FillPath(b,path);
        using(var path=new GraphicsPath()){
            path.AddBezier(10,33,20,16,36,17,46,30);
            path.AddLine(46,30,54,23);path.AddLine(54,23,54,43);path.AddLine(54,43,46,36);
            path.AddBezier(46,36,36,49,20,50,10,33);
            g.FillPath(Brushes.White,path);
        }
        using(var b=new SolidBrush(Green))g.FillEllipse(b,19,29,6,6);
        using(var p=new Pen(Green,3))g.DrawBezier(p,32,19,40,29,40,37,32,47);
        g.FillEllipse(Brushes.PaleGoldenrod,11,13,7,7);
        g.Restore(state);
    }
}

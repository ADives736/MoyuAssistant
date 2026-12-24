using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

sealed partial class TideWindow {
    static Color C(int n,int a=255){return Color.FromArgb(a,(n>>16)&255,(n>>8)&255,n&255);}
    static readonly Color gold=C(0xffdc8c),ice=C(0xe8f6ff),dim=C(0x9ab8cd),deep=C(0x08182e);
    static readonly int[] tint={0xff4158,0x1acbff,0xffb125,0x27dc94,0xcb69ff};
    static readonly int[] edge={0x700a32,0x083da0,0xb94600,0x006457,0x5220b0};
    static readonly string[] marks={"◆","✦","●","▲","■"};
    readonly Bitmap[] sprites=new Bitmap[5];
    Bitmap field;
    static void Txt(Graphics g,string text,float x,float y,float size,Color color,bool bold=false,string font="Microsoft YaHei UI"){
        using(var f=new Font(font,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,f,b,x,y,fmt);
    }
    static void Oval(Graphics g,float x,float y,float r,Color color){
        using(var b=new SolidBrush(color))g.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
    static void Ring(Graphics g,float x,float y,float r,Color color,float w){
        using(var p=new Pen(color,w))g.DrawEllipse(p,x-r,y-r,2*r,2*r);
    }
    static void Line(Graphics g,float x,float y,float a,float b,Color color,float width){
        using(var p=new Pen(color,width)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,a,b);}
    }
    static void Glow(Graphics g,float x,float y,float r,Color color){
        using(var p=new GraphicsPath()){
            p.AddEllipse(x-r,y-r,r*2,r*2);
            using(var brush=new PathGradientBrush(p)){
                brush.CenterColor=color;brush.SurroundColors=new[]{Color.FromArgb(0,color)};
                g.FillPath(brush,p);
            }
        }
    }
    static void Star(Graphics g,float x,float y,float r,Color c){
        using(var b=new SolidBrush(c))g.FillPolygon(b,new[]{new PointF(x,y-r),new PointF(x+.17f*r,y-.17f*r),
            new PointF(x+.78f*r,y),new PointF(x+.17f*r,y+.17f*r),new PointF(x,y+r),
            new PointF(x-.17f*r,y+.17f*r),new PointF(x-.78f*r,y),new PointF(x-.17f*r,y-.17f*r)});
    }
    static void Gem(Graphics g,float x,float y,float r,int hue){
        var t=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r/17,r/17);
        Oval(g,0,1.6f,17.6f,C(0x020b18,200));
        Oval(g,0,0,16.9f,C(edge[hue]));
        Glow(g,-2,-3,16.6f,C(tint[hue]));
        using(var p=new GraphicsPath()){
            p.AddEllipse(-15,-16,30,30);
            using(var b=new PathGradientBrush(p)){
                b.CenterPoint=new PointF(-2,-5);
                b.CenterColor=C(tint[hue]);b.SurroundColors=new[]{C(edge[hue])};
                b.FocusScales=new PointF(.36f,.36f);
                g.FillPath(b,p);
            }
        }
        using(var p=new Pen(C(tint[hue]),2.8f))g.DrawArc(p,-13,-12,26,26,25,130);
        using(var b=new LinearGradientBrush(new Point(0,-15),new Point(0,-3),C(0xffffff,195),C(0xffffff,0)))
            g.FillEllipse(b,-10,-14,20,10);
        Oval(g,-7,-10,2.3f,Color.White);
        Ring(g,0,0,16.1f,C(tint[hue]),1.35f);
        Ring(g,0,0,15.4f,C(0xffffff,100),.75f);
        Txt(g,marks[hue],0,1,12,C(0xffffff,217),true,"Segoe UI Symbol");
        g.Restore(t);
    }
    public static void GameIcon(Graphics g){
        using(var p=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,61),C(0x263e88),C(0x0c193b)))g.FillPath(b,p);
        Ring(g,30,30,22,gold,1.5f);
        Gem(g,20,36,12,1);Gem(g,40,36,12,0);Gem(g,30,19,12,2);
        Star(g,48,10,6,Color.White);
    }
    void DrawGem(Graphics g,PointF pos,int hue,float radius=17){
        if(sprites[hue]==null){
            var bmp=new Bitmap(120,120,PixelFormat.Format32bppPArgb);
            using(var brush=Graphics.FromImage(bmp)){
                brush.SmoothingMode=SmoothingMode.AntiAlias;brush.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                Gem(brush,60,60,51,hue);
            }
            sprites[hue]=bmp;
        }
        float r=radius*20/17;
        g.DrawImage(sprites[hue],new RectangleF(pos.X-r,pos.Y-r,2*r,2*r));
    }
    static void Landscape(Graphics g,int level){
        var rng=new Random(83+level);
        int[] glow={0x28508f,0x6d4089,0x177983};
        using(var b=new LinearGradientBrush(new Point(0,74),new Point(0,655),C(0x08162e),C(glow[level])))g.FillRectangle(b,0,74,W,582);
        Glow(g,410,364,305,C(0x16acda,95));Glow(g,850,227,261,C(0x9074fa,77));
        for(int j=0;j<410;j++){
            var x=rng.Next(W);var y=rng.Next(80,590);
            Oval(g,x,y,(float)(rng.NextDouble()*1.25+.3),C(0xd9feff,rng.Next(45,225)));
            if(j%19==0){Glow(g,x,y,13,C(0x73dfff,190));Star(g,x,y,rng.Next(4,8),ice);}
        }
        for(int k=0;k<6;k++){
            int x=rng.Next(190,W),y=rng.Next(160,390);
            using(var brush=new LinearGradientBrush(new Point(x,y),new Point(x-79,y+45),C(0xffffff,0),C(0x7ccbf9,150)))
            using(var pen=new Pen(brush,1.5f))g.DrawLine(pen,x,y,x-79,y+45);
            Star(g,x-79,y+45,3,ice);
        }
        for(int row=0;row<3;row++){
            var points=new PointF[54];points[0]=new PointF(0,658);
            for(int i=0;i<52;i++){
                float y=(float)(420+row*68+70*Math.Sin(i*.27+row*.95)+rng.Next(-31,30));
                points[i+1]=new PointF(i*21,Math.Min(650,y));
            }
            points[53]=new PointF(W,658);
            using(var b=new SolidBrush(C(0x051930,72+row*43)))g.FillPolygon(b,points);
        }
        for(int i=0;i<130;i++){
            int x=rng.Next(-5,W+5),y=657,r=rng.Next(25,100)+(int)(65*Math.Cos(x*.012));
            if(r<=0)continue;
            using(var b=new SolidBrush(C(0x06192b,200))){
                for(int j=0;j<3;j++){
                    int span=(int)(r*(.12+.05*j)),top=y-r+j*r/4;
                    g.FillPolygon(b,new[]{new Point(x,top),new Point(x-span,top+r/2),new Point(x+span,top+r/2)});
                }
            }
        }
        int moonX=new[]{850,742,309}[level],moonY=new[]{219,385,339}[level];
        Glow(g,moonX,moonY,100,C(0xffde97,109));
        using(var p=new GraphicsPath()){
            p.AddArc(moonX-35,moonY-35,70,70,45,243);
            p.AddBezier(moonX+11,moonY-33,moonX-26,moonY-16,moonX-8,moonY+29,moonX+25,moonY+25);
            using(var b=new SolidBrush(C(0xffedb4,230)))g.FillPath(b,p);
        }
        Star(g,moonX+19,moonY-6,10,gold);
    }
    void BuildField(){
        field=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(field)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(field.Width/(float)W,field.Height/(float)H);g.Clear(deep);
            var state=g.Save();g.SetClip(new Rectangle(0,76,W,574));
            Landscape(g,game.Level);
            var path=game.Path;var pts=new PointF[path.Length/5+1];
            for(int i=0;i<pts.Length;i++)pts[i]=path.Points[i*5];
            int[] colors={0x051524,0x956732,0xf9d077,0x334055,0x10223a,0x0b1a30};
            int[] widths={55,50,47,44,39,31};
            for(int i=0;i<widths.Length;i++){
                using(var p=new Pen(C(colors[i]),widths[i])){
                    p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;g.DrawLines(p,pts);
                }
            }
            for(int j=12;j<path.Length;j+=21){
                var a=path.At(j);Oval(g,a.X,a.Y,1.6f,C(0x537195));
            }
            for(int j=106;j<path.Length-64;j+=206){
                var a=path.At(j-5);var b=path.At(j+4);
                float dx=b.X-a.X,dy=b.Y-a.Y;
                var c=j>path.Length-400?C(0xff785c):C(0x7dc0c2);
                Line(g,a.X-dy*.73f,a.Y+dx*.73f,b.X,b.Y,c,2.5f);
                Line(g,a.X+dy*.73f,a.Y-dx*.73f,b.X,b.Y,c,2.5f);
            }
            var start=path.At(0);Oval(g,start.X,start.Y,25,deep);Ring(g,start.X,start.Y,24,gold,3);Star(g,start.X,start.Y,16,gold);
            g.Restore(state);
        }
    }
    void Portal(Graphics g){
        var end=game.Path.At(game.Path.Length);
        var t=g.Save();g.TranslateTransform(end.X,end.Y);g.RotateTransform((float)(game.Clock*45));
        Glow(g,0,0,57,C(0xff4537,190));Oval(g,0,0,29,C(0x370e28));Ring(g,0,0,29,gold,2.5f);
        for(int j=0;j<3;j++){
            using(var p=new Pen(C(0xff6849),4))g.DrawArc(p,-23,-23,46,46,0,91);
            using(var p=new Pen(C(0xffb869),2))g.DrawArc(p,-16,-16,32,32,22,94);
            g.RotateTransform(120);
        }
        Oval(g,0,0,10,deep);g.Restore(t);
    }
    void Cannon(Graphics g){
        var t=g.Save();g.TranslateTransform(TideGame.CX,TideGame.CY);
        Glow(g,0,0,108,C(0x67ebf6,170));
        for(int j=0;j<8;j++){Star(g,0,-59,13,gold);g.RotateTransform(45);}
        Oval(g,0,0,56,deep);Ring(g,0,0,53,gold,3);Ring(g,0,0,47,C(0x71d5d7),1.2f);
        for(int i=0;i<24;i++){Oval(g,0,-47,1.7f,gold);g.RotateTransform(15);}
        g.RotateTransform((float)(game.Aim*180/Math.PI));
        if(game.CanFire){
            double d=game.Sight();
            for(float x=82;x<d-9;x+=14){
                Oval(g,x,0,2.1f,C(0xffffff,192));
            }
            if(d<570)Ring(g,(float)d,0,12,C(tint[game.Current]),2);
        }
        g.TranslateTransform((float)(-game.Recoil*54),0);
        using(var b=new LinearGradientBrush(new Point(0,-19),new Point(0,20),C(0xffe8a7),C(0xb06020)))
            g.FillRectangle(b,19,-17,45,34);
        using(var b=new SolidBrush(C(0x224878)))g.FillRectangle(b,26,-11,38,22);
        Line(g,61,-16,61,16,gold,7);
        Line(g,68,-11,68,11,C(tint[game.Current]),4);
        Oval(g,0,0,39,C(0x16325b));Ring(g,0,0,38,gold,2);Ring(g,0,0,32,C(0x528c97),2);
        g.Restore(t);
        DrawGem(g,new PointF(TideGame.CX,TideGame.CY),game.Current,28);
        var next=new PointF(TideGame.CX-50*(float)Math.Cos(game.Aim),TideGame.CY-50*(float)Math.Sin(game.Aim));
        Oval(g,next.X,next.Y,17,deep);Ring(g,next.X,next.Y,17,gold,1.8f);DrawGem(g,next,game.Next,13);
    }
}

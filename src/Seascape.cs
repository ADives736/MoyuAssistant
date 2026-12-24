using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Fixed-seed vector wallpaper, rendered only when the palette changes.
static class Seascape {
    static readonly int[][] Colors={
        new[]{0x86CFED,0xC6EAF3,0xFFF1CB,0xFFEFAC,0x9DBFC1,0x659EAD,0x286578,0x8ACBD4,0x21879C,0x075069,0xFFF9DD,0xFF6441},
        new[]{0xCCAACE,0xFFD2B3,0xFFB16D,0xFFFAC6,0xD99388,0xA16B7B,0x493E64,0xFFA16D,0x926184,0x352E5E,0xFFF4CE,0xFF503B},
        new[]{0x102149,0x24477E,0x9587AF,0xFFEDBC,0x6C6D9B,0x394C79,0x142C51,0x587BA4,0x254B7A,0x0A1834,0xEBE4CC,0xF39F46}
    };
    static Color C(int n,int a=255){return Color.FromArgb(a,(n>>16)&255,(n>>8)&255,n&255);}
    static void Gradient(Graphics g,int y1,int y2,Color a,Color b){
        using(var brush=new LinearGradientBrush(new Point(0,y1),new Point(0,y2),a,b)){
            brush.WrapMode=WrapMode.TileFlipXY;
            g.FillRectangle(brush,0,y1,391,y2-y1+1);
        }
    }
    static void Oval(Graphics g,Color color,float x,float y,float w,float h){
        using(var b=new SolidBrush(color))g.FillEllipse(b,x,y,w,h);
    }
    static void Poly(Graphics g,Color color,params int[] pts){
        Point[] p=new Point[pts.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Point(pts[i*2],pts[i*2+1]);
        using(var b=new SolidBrush(color))g.FillPolygon(b,p);
    }
    static void Line(Graphics g,Color color,float width,float x1,float y1,float x2,float y2){
        using(var p=new Pen(color,width)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x1,y1,x2,y2);}
    }
    static void Ridge(Graphics g,Random r,Color color,int baseline,params int[] pts){
        var line=new System.Collections.Generic.List<PointF>();
        line.Add(new PointF(pts[0],baseline));
        double noise=0;
        for(int i=2;i<pts.Length;i+=2){
            for(int x=pts[i-2];x<pts[i];x+=2){
                double k=(x-pts[i-2])/(double)(pts[i]-pts[i-2]);
                noise=noise*.78+r.NextDouble()*2.9-1.45;
                line.Add(new PointF(x,(float)(pts[i-1]*(1-k)+pts[i+1]*k+noise)));
            }
        }
        line.Add(new PointF(pts[pts.Length-2],baseline));
        using(var brush=new SolidBrush(color))g.FillPolygon(brush,line.ToArray());
    }
    public static Bitmap Render(Size size,int theme){
        var bmp=new Bitmap(size.Width,size.Height);
        using(var g=Graphics.FromImage(bmp)){
            int[] p=Colors[theme];var r=new Random(37);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size.Width/390f,size.Height/700f);
            Gradient(g,-1,233,C(p[0]),C(p[1]));Gradient(g,233,434,C(p[1]),C(p[2]));
            if(theme==2){
                for(int i=0;i<175;i++){
                    float d=(float)(.5+r.NextDouble()*1.55);
                    Oval(g,C(0xffffff,r.Next(50,195)),r.Next(390),r.Next(330),d,d);
                }
            }else{
                for(int j=0;j<14;j++){
                    int x=r.Next(-60,415),y=r.Next(252,397);
                    for(int k=0;k<5;k++){
                        int w=r.Next(24,96),d=r.Next(1,7);
                        Oval(g,C(0xffffff,48),x+r.Next(-24,36),y+r.Next(-4,5),w,d);
                    }
                }
            }
            for(int i=16;i>0;i--){
                float rad=38+i*4;
                Oval(g,C(p[3],7),278-rad,345-rad,rad*2,rad*2);
            }
            Oval(g,theme==2?C(p[3]):C(0xFFFDE7),242,309,72,72);
            if(theme!=2){
                for(int i=0;i<5;i++){
                    int x=new[]{169,202,148,185,105}[i],y=new[]{322,306,336,340,325}[i];
                    int s=new[]{9,6,5,4,3}[i];
                    using(var pen=new Pen(C(p[6],205),i<2?1.6f:1.1f)){
                        g.DrawBezier(pen,x-s,y-s*.55f,x-s*.5f,y-s*.5f,x-1,y-1,x,y+1);
                        g.DrawBezier(pen,x,y+1,x+1,y-2,x+s*.6f,y-s*.35f,x+s,y-s*.23f);
                    }
                }
            }
            Ridge(g,r,C(p[4]),437,-4,355,30,377,66,368,133,401,204,365,225,377,260,400,309,380,375,337,400,344);
            Ridge(g,r,C(p[5]),437,-5,351,42,371,65,389,106,400,125,416,158,422,192,424,233,410,279,398,330,395,398,361);
            Gradient(g,432,556,C(p[7]),C(p[8]));Gradient(g,556,701,C(p[8]),C(p[9]));
            for(int i=0;i<490;i++){
                int y=r.Next(433,701),x=r.Next(-10,390);
                Line(g,C(i%3==0?p[9]:p[10],r.Next(10,62)),(float)(.38+(y-430)/220.0),x,y,x+r.Next(3,46),y);
            }
            for(int i=0;i<195;i++){
                int y=r.Next(432,587),w=9+(y-432)/4,x=278+r.Next(-w,w);
                Line(g,C(p[10],r.Next(45,205)),(float)(.5+r.NextDouble()*1.4),x-5,y,x+r.Next(1,14),y);
            }
            Ridge(g,r,C(p[6]),446,-4,391,17,399,71,412,92,430,154,442,176,446);
            Ridge(g,r,C(p[6]),435,284,435,324,424,364,407,397,391);
            for(int i=0;i<36;i++){
                int x=r.Next(0,48),y=391+x/3,h=r.Next(5,22);
                Poly(g,C(p[6]),x-4,y+8,x,y-h,x+4,y+8);
            }
            // White beacon on the left promontory.
            Poly(g,C(p[10]),59,378,69,378,72,413,56,410);
            Poly(g,C(p[5]),66,378,69,378,72,413,66,412);
            Poly(g,C(p[11]),58,391,70,391,71,397,58,397);
            Poly(g,C(p[9]),57,379,57,374,71,374,71,379);
            Poly(g,C(p[11]),55,374,64,367,73,374);
            Line(g,C(p[3]),2,63,376,65,376);Line(g,C(p[9]),2,63,403,63,409);
            Poly(g,C(p[10]),74,406,89,406,89,427,74,422);
            Poly(g,C(p[11]),71,408,81,401,92,408);
            Ridge(g,r,C(p[6]),441,45,412,73,410,89,417,115,433,135,438);
            for(int i=0;i<65;i++){
                int x=r.Next(-8,129),y=r.Next(446,485-x/4);
                Line(g,C(p[6],r.Next(30,110)),1.2f,x,y,x+r.Next(5,22),y);
            }
            // A small lateen sailboat and broken reflection.
            for(int i=0;i<40;i++){
                int y=r.Next(530,585),x=r.Next(216,249);
                Line(g,C(x>233?p[11]:p[10],r.Next(40,155)),1.4f,x-6,y,x+4,y);
            }
            Line(g,C(p[9]),1.7f,230,458,230,519);
            Poly(g,C(p[10]),227,465,227,508,193,511);
            using(var b=new SolidBrush(C(p[11])))using(var path=new GraphicsPath()){
                path.AddBezier(233,460,245,477,254,494,260,508);path.AddLine(260,508,233,505);path.CloseFigure();g.FillPath(b,path);
            }
            Poly(g,C(p[11]),230,457,216,460,230,463);
            Poly(g,C(p[9]),190,515,266,515,254,527,205,527);
            Line(g,C(p[10]),2.8f,192,517,263,517);
            Line(g,C(p[10],210),1,182,528,224,528);
            Line(g,C(p[10],190),1,241,529,281,529);
            for(int i=0;i<33;i++){
                int x=r.Next(13,385),y=r.Next(481,617);
                if(x>=183&&x<=268&&y<534)continue;
                Line(g,C(p[10],170),.9f,x-3,y,x+3,y);Line(g,C(p[10],170),.9f,x,y-2,x,y+2);
            }
        }
        return bmp;
    }
}

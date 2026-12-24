using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;

// Foreshortened projection of the table. Height separates rails, faces and shadows.
static partial class PinArt {
    public const int W=840,H=830;
    static readonly Color Sky=C(0x73ecff),Gold=C(0xffbd60),Lilac=C(0xb695ff),Ice=C(0xe1f6ff),Ink=C(0x090f20);
    static readonly Color[] Lamp={Gold,Sky,Lilac};
    static Color C(int n,int alpha=255){return Color.FromArgb(alpha,(n>>16)&255,(n>>8)&255,n&255);}
    static PointF P(double x,double y,double h=0){
        double z=y/780;
        return new PointF((float)(279+(x-270)*(.81+.19*z)),(float)(22+y*(.88+.12*z)-h));
    }
    static void Txt(Graphics g,string t,Color c,float size,float x,float y,bool bold=false,string face="Microsoft YaHei UI"){
        using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(t,f,b,x,y,sf);
    }
    static void Line(Graphics g,Color c,float width,PointF a,PointF b){
        using(var p=new Pen(c,width)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,a,b);}
    }
    static void Poly(Graphics g,Color c,params PointF[] pts){using(var b=new SolidBrush(c))g.FillPolygon(b,pts);}
    static void Disc(Graphics g,Color c,PointF a,float r){using(var b=new SolidBrush(c))g.FillEllipse(b,a.X-r,a.Y-r,r*2,r*2);}
    static void Ring(Graphics g,Color c,PointF a,float r,float width){using(var p=new Pen(c,width))g.DrawEllipse(p,a.X-r,a.Y-r,2*r,2*r);}
    static void Fade(Graphics g,Color c,PointF a,float r){
        using(var p=new GraphicsPath()){
            p.AddEllipse(a.X-r,a.Y-r,2*r,2*r);
            using(var b=new PathGradientBrush(p)){b.CenterColor=c;b.SurroundColors=new[]{Color.FromArgb(0,c)};g.FillPath(b,p);}
        }
    }
    static void Box(Graphics g,Color c,int x,int y,int w,int h,int r,Color edge){
        using(var path=Ui.Round(new Rectangle(x,y,w,h),r))
        using(var b=new SolidBrush(c))using(var pen=new Pen(edge,1.2f)){
            g.FillPath(b,path);g.DrawPath(pen,path);
        }
    }
    static void Band(Graphics g,Color c,float w,double x,double y,double u,double v,double z=0){
        Line(g,c,w,P(x,y,z),P(u,v,z));
    }
    public static void Sphere(Graphics g,float x,float y,float r){
        using(var b=new LinearGradientBrush(new PointF(x,y-r),new PointF(x,y+r),Color.White,Ink)){
            b.InterpolationColors=new ColorBlend{
                Colors=new[]{C(0xc6fbff),C(0x7297c5),C(0x293b73),C(0xc0f1ff),C(0x3b5182),C(0x101730),C(0x8bdbfc)},
                Positions=new[]{0f,.24f,.48f,.515f,.68f,.89f,1f}};
            b.WrapMode=WrapMode.TileFlipXY;
            g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        Fade(g,Color.White,new PointF(x-r*.32f,y-r*.48f),r*.7f);
        Disc(g,Color.White,new PointF(x-r*.32f,y-r*.48f),r*.24f);
        Ring(g,C(0xd5faff),new PointF(x,y),r,.85f);
    }
    static void Planet(Graphics g){
        var t=g.Save();var m=P(249,445);g.TranslateTransform(m.X,m.Y);g.RotateTransform(-19);
        var center=PointF.Empty;
        Fade(g,C(0x973bed,150),center,145);
        using(var p=new Pen(C(0xfaa8ac),3))g.DrawEllipse(p,-112,-21,224,42);
        using(var path=new GraphicsPath()){
            path.AddEllipse(-64,-64,128,128);
            using(var b=new LinearGradientBrush(new Point(0,-65),new Point(0,65),C(0xffc281),C(0x28174f))){
                b.InterpolationColors=new ColorBlend{Colors=new[]{C(0xffeba1),C(0xf6775e),C(0xa2388c),C(0x21204a),Ink},Positions=new[]{0,.20f,.52f,.86f,1}};
                g.FillPath(b,path);
            }
            var clip=g.Save();g.SetClip(path,CombineMode.Intersect);
            var r=new Random(9);
            for(int i=0;i<36;i++){
                int y=r.Next(-58,56);
                using(var p=new Pen(i%2==0?C(0x431943,60):C(0xffc896,85),r.Next(1,5)))g.DrawBezier(p,-74,y-8,-30,y+4,35,y+4,74,y-7);
            }
            Fade(g,C(0x090e32,245),new PointF(39,40),90);
            g.Restore(clip);
        }
        Ring(g,C(0xfec5a5,180),center,64,1.8f);
        for(int i=0;i<4;i++){
            int a=98+i*7;
            using(var p=new Pen(i==1?C(0xffca77):C(0xff898e,185),i==1?5:1.5f))g.DrawArc(p,-a,-a/5,a*2,a*2/5,0,180);
        }
        g.Restore(t);
    }
    static void StarField(Graphics g){
        var rand=new Random(73);
        Fade(g,C(0x33369b),P(108,186),275);Fade(g,C(0x004971),P(442,534),245);
        Fade(g,C(0x402271),P(184,478),268);
        for(int i=0;i<610;i++){
            var a=P(rand.Next(20,509),rand.Next(25,746));
            Disc(g,C(0xe6faff,rand.Next(52,222)),a,(float)rand.NextDouble()*1.2f+.18f);
            if(i%23==0){
                Fade(g,Sky,a,6);
                Line(g,Ice,.9f,new PointF(a.X-3,a.Y),new PointF(a.X+3,a.Y));
                Line(g,Ice,.9f,new PointF(a.X,a.Y-4),new PointF(a.X,a.Y+4));
            }
        }
        for(int a=160;a<252;a+=28)Ring(g,C(0x73baff,49),P(249,445),a,.85f);
        Planet(g);
        for(int i=0;i<2;i++){
            int s=i==0?1:-1,z=i==0?0:498;
            Poly(g,C(0x292553),P(z+s*22,232),P(z+s*76,293),P(z+s*22,378));
            Poly(g,C(0x201944),P(z+s*84,492),P(z+s*85,572),P(z+s*159,623));
            for(int j=0;j<3;j++){
                int u=z+s*(106+j*11),y=457-j*28;
                Poly(g,C(0x69e7ff,180-j*32),P(u,y-10),P(u-11,y+6),P(u,y+1),P(u+11,y+6));
            }
            for(int j=0;j<6;j++)Band(g,C(0xffc268,172),3,z+s*42,481+j*17,z+s*58,474+j*17);
        }
        var v=P(249,567);
        Txt(g,"O R B I T   /   0 9",C(0x9cdbf4),14,v.X,v.Y,true,"Consolas");
        for(int i=0;i<3;i++){
            int y=590+i*16;
            Band(g,C(0x58dfff,180-i*47),4,221+i*5,y+9,249,y);Band(g,C(0x58dfff,180-i*47),4,249,y,277-i*5,y+9);
        }
    }
    static void Rails(Graphics g,Pinball m){
        // Draw entire layers before highlights to keep the curved track continuous.
        float[] widths={21,15,13,10,6,2};
        Color[] colors={C(0x050b19,145),C(0x080d21),C(0x475583),C(0x1a2744),C(0x788eae),C(0xc9effb)};
        int[] heights={-4,0,3,6,8,10};
        for(int i=0;i<widths.Length;i++)foreach(var rail in m.Rails){
            var c=colors[i];
            if(i>=4&&rail.Kind>0)c=i==5?Ice:rail.Kind<2?C(0x3bb0d3):rail.Kind<4?C(0xb65df8):C(0xf46830);
            Band(g,c,widths[i],rail.X,rail.Y,rail.U,rail.V,heights[i]);
        }
        for(int i=0;i<2;i++){
            int s=i==0?1:-1,z=i==0?0:498;
            for(int j=0;j<3;j++){
                int x=z+s*(97+10*j),y=534+18*j;
                Band(g,Gold,3,x,y,x+s*7,y+12,3);
            }
            for(int j=0;j<4;j++){
                int x=z+s*(37+10*j),y=254+11*j;
                Band(g,Lilac,2,x,y,x,y+14,4);
            }
            for(int j=0;j<2;j++){
                var a=P(z+s*85,496+j*74,10);Disc(g,Ink,a,6);Sphere(g,a.X,a.Y,4);
            }
        }
        for(int i=0;i<4;i++){
            var u=P(126+i*82,95,10);
            Disc(g,Ink,u,6);Disc(g,Sky,u,3.8f);
        }
        Band(g,C(0x566d8d),3,478,158,521,158);
        for(int y=184;y<665;y+=34){
            Band(g,C(0x4696ae),2,490,y+9,500,y);Band(g,C(0x4696ae),2,500,y,510,y+9);
        }
        for(int i=0;i<3;i++){
            var b=m.Bumps[i];var u=P(b.X,b.Y);int rad=29;
            Disc(g,C(0x03081a,200),P(b.X,b.Y+6),rad+5);
            Disc(g,C(0x59678c),u,rad+2);Ring(g,Ice,u,rad,2);
            Disc(g,Ink,P(b.X,b.Y,7),rad);Ring(g,C(0xfa6945),P(b.X,b.Y,7),rad-2,4);
            for(int j=0;j<12;j++){
                double a=j*Math.PI/6;
                Disc(g,Gold,P(b.X+26*Math.Cos(a),b.Y+24*Math.Sin(a),8),1.45f);
            }
        }
    }
    public static void Setup(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    }
    public static Bitmap Backdrop(Pinball m,Size size){
        var bmp=new Bitmap(size.Width,size.Height);
        using(var g=Graphics.FromImage(bmp)){
            Setup(g);g.ScaleTransform(size.Width/(float)W,size.Height/(float)H);
            g.Clear(C(0x080e1b));
            for(int j=0;j<H;j+=5)Line(g,C(0x233144,65),1,new PointF(0,j),new PointF(W,j));
            PointF[] shell={P(0,2),P(540,2),P(540,785),P(0,785)};
            Poly(g,C(0x405176),shell);
            var s=g.Save();
            using(var path=new GraphicsPath()){
                var rim=new List<PointF>();
                for(int j=0;j<37;j++)rim.Add(P(m.Rails[j].X,m.Rails[j].Y));
                rim.Add(P(522,158));rim.Add(P(522,758));rim.Add(P(477,758));rim.Add(P(477,560));
                rim.Add(P(444,617));rim.Add(P(359,681));rim.Add(P(290,763));rim.Add(P(208,763));rim.Add(P(139,681));rim.Add(P(54,617));rim.Add(P(22,560));
                path.AddPolygon(rim.ToArray());g.SetClip(path);
                using(var field=new SolidBrush(C(0x101933)))g.FillPath(field,path);
                StarField(g);
            }
            g.Restore(s);
            for(int i=0;i<2;i++){
                int z=i==0?0:540,sign=i==0?1:-1;
                Band(g,Ink,14,z+8*sign,12,z+8*sign,773);
                Band(g,C(0x899db6),2,z+3*sign,10,z+3*sign,775);
                for(int j=0;j<11;j++){
                    int y=43+65*j;
                    Band(g,j%4==1?Gold:Sky,3,z+8*sign,y,z+8*sign,y+39);
                }
                int a=i==0?0:498;
                Poly(g,C(0x1c2940),P(a+sign*21,601),P(a+sign*185,745),P(a+sign*185,768),P(a+sign*21,768));
                for(int j=0;j<4;j++)Band(g,C(0x465875),3,a+sign*36,647+24*j,a+sign*(151-26*j),746);
                for(int j=0;j<2;j++){
                    var b=P(z+sign*11,j==0?15:771);
                    Sphere(g,b.X,b.Y,5.5f);Line(g,Ink,1.7f,new PointF(b.X-2,b.Y+2),new PointF(b.X+2,b.Y-2));
                }
            }
            Rails(g,m);
            Dashboard(g);
        }
        return bmp;
    }
}

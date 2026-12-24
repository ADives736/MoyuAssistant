using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class WoodFish {
    static Color WoodColor(int rgb,int alpha=255){
        return Color.FromArgb(alpha,rgb>>16,(rgb>>8)&255,rgb&255);
    }
    static void WoodOval(Graphics g,int rgb,int x,int y,int w,int h,int alpha=255){
        using(var b=new SolidBrush(WoodColor(rgb,alpha)))g.FillEllipse(b,x,y,w,h);
    }
    static LinearGradientBrush WoodShade(int y,int height,int light,int dark){
        return new LinearGradientBrush(new Point(0,y),new Point(0,y+height),WoodColor(light),WoodColor(dark)){WrapMode=WrapMode.TileFlipXY};
    }
    static void Cushion(Graphics g){
        for(int n=0;n<4;n++)WoodOval(g,0x061e32,34-n*2,516+n,114+n*4,23,32);
        WoodOval(g,0x771f21,34,503,114,34);
        using(var b=WoodShade(505,30,0xff7050,0xb01d24))g.FillEllipse(b,34,502,114,32);
        using(var p=new Pen(WoodColor(0xffc35c),1.9f))g.DrawArc(p,35,501,112,28,1,178);
        using(var p=new Pen(WoodColor(0x7b1b27,165),1.5f)){
            for(int a=-2;a<=2;a++)g.DrawLine(p,91+a*17,529-a*a,91+a*19,535-a*a);
        }
        WoodOval(g,0x9a2721,41,502,100,23);
        WoodOval(g,0x621e15,46,505,89,19);
    }
    static void WoodBody(Graphics g){
        // A carved loop at the back and the sound slit on the near side.
        using(var p=new Pen(WoodColor(0x51200e),15))g.DrawEllipse(p,104,465,34,35);
        using(var p=new Pen(WoodColor(0xb8541d),11))g.DrawEllipse(p,104,463,34,35);
        using(var p=new Pen(WoodColor(0xfdad53),2.5f))g.DrawArc(p,102,460,39,40,215,133);
        using(var shape=new GraphicsPath()){
            shape.AddBezier(39,489,40,469,55,454,82,454);
            shape.AddBezier(82,454,112,454,127,471,132,490);
            shape.AddBezier(132,490,144,511,119,523,87,523);
            shape.AddBezier(87,523,56,523,36,514,39,489);
            shape.CloseFigure();
            using(var b=WoodShade(454,69,0xf8ab50,0x67240e))g.FillPath(b,shape);
            var s=g.Save();g.SetClip(shape,CombineMode.Intersect);
            using(var b=WoodShade(453,62,0xffc168,0xab4512))g.FillEllipse(b,32,451,93,63);
            using(var b=WoodShade(452,49,0xffdb88,0xdb6d20))g.FillEllipse(b,40,453,73,44);
            using(var grain=new Pen(WoodColor(0x8d350f,86),1.1f))
            using(var light=new Pen(WoodColor(0xffcb79,117),1.2f)){
                for(int i=0;i<5;i++){
                    g.DrawBezier(grain,39,481-i*4,58,489-i*4,99,483-i*4,111+i*5,461+i*3);
                    g.DrawBezier(light,42,482-i*4,58,490-i*4,99,484-i*4,111+i*5,462+i*3);
                }
                for(int i=0;i<3;i++){
                    g.DrawBezier(grain,38,498+i*6,58,519+i*6,115,511+i*5,135,482+i*6);
                    g.DrawBezier(light,38,499+i*6,58,520+i*6,115,512+i*5,135,483+i*6);
                }
            }
            using(var p=new Pen(WoodColor(0xffedb6,176),3.5f)){
                p.StartCap=p.EndCap=LineCap.Round;
                g.DrawBezier(p,54,470,58,465,63,463,70,461);
            }
            g.Restore(s);
            using(var p=new Pen(WoodColor(0x63270d),2.3f))g.DrawPath(p,shape);
        }
        using(var slot=new GraphicsPath()){
            slot.AddBezier(39,482,49,491,67,493,85,489);
            slot.AddLine(85,489,85,496);slot.AddBezier(85,496,68,501,48,499,39,494);
            slot.CloseFigure();
            using(var p=new Pen(WoodColor(0xf1943c),2))g.DrawPath(p,slot);
            using(var b=new SolidBrush(WoodColor(0x311108)))g.FillPath(b,slot);
        }
        WoodOval(g,0xf49a43,77,482,23,23);
        WoodOval(g,0x42170b,77,481,23,22);
        WoodOval(g,0x240e09,78,485,19,17);
        using(var p=new Pen(WoodColor(0x65210b),2))g.DrawBezier(p,39,482,50,491,66,493,83,489);
    }
    static void Mallet(Graphics g,float hit){
        var state=g.Save();g.TranslateTransform(168,465);
        g.RotateTransform(33-20*hit);
        using(var p=new Pen(WoodColor(0x582514),9)){
            p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,-61,0,0,0);
        }
        using(var p=new Pen(WoodColor(0xe18c41),5.5f)){
            p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,-61,-.7f,0,-.7f);
        }
        using(var p=new Pen(WoodColor(0xffce73),1.5f))g.DrawLine(p,-53,-2,-2,-2);
        using(var p=new Pen(WoodColor(0xb52d25),3)){
            for(int x=-52;x<=-46;x+=3)g.DrawLine(p,x,-4,x,4);
        }
        WoodOval(g,0x602709,-78,-13,27,27);
        using(var b=WoodShade(-13,25,0xffda89,0xbf5b19))g.FillEllipse(b,-76,-12,23,23);
        WoodOval(g,0xffedb7,-73,-8,8,5);
        g.Restore(state);
    }
    static readonly Color Ink=WoodColor(0x512d21),Ochre=WoodColor(0x925125);
    static void TextAt(Graphics g,string text,Color color,float size,float x,float y,bool bold=false,string face="Microsoft YaHei UI"){
        using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,font,b,x,y,f);
    }
    public static void DrawIcon(Graphics g){
        using(var path=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var bg=WoodShade(0,60,0xffe8ad,0xedac56))g.FillPath(bg,path);
        var state=g.Save();
        g.TranslateTransform(26,35);g.ScaleTransform(.37f,.37f);g.TranslateTransform(-90,-492);
        Cushion(g);WoodBody(g);Mallet(g,.15f);
        g.Restore(state);
    }
    static void Mist(Graphics g,int color,int opacity,int y,params Point[] ridge){
        using(var path=new GraphicsPath()){
            path.AddCurve(ridge,.38f);
            path.AddLine(400,y,-10,y);path.CloseFigure();
            using(var b=new LinearGradientBrush(new Point(0,y-168),new Point(0,y),WoodColor(color,opacity),WoodColor(color,0)))g.FillPath(b,path);
        }
    }
    static void Landscape(Graphics g){
        using(var sky=WoodShade(0,700,0xfff8e9,0xf5e2c4))g.FillRectangle(sky,0,0,391,701);
        using(var sun=WoodShade(247,278,0xffda95,0xffecd2))g.FillEllipse(sun,57,247,276,276);
        using(var ring=new Pen(WoodColor(0xd99a4e,132),1.1f))g.DrawEllipse(ring,50,240,290,290);
        Mist(g,0xcd884e,110,516,new Point(-10,359),new Point(27,346),new Point(59,370),new Point(122,384),
            new Point(173,420),new Point(222,411),new Point(287,367),new Point(323,363),new Point(382,326),new Point(400,330));
        Mist(g,0xac6436,110,556,new Point(-10,395),new Point(25,405),new Point(65,398),new Point(135,451),
            new Point(233,468),new Point(280,433),new Point(323,425),new Point(360,391),new Point(400,382));
        Mist(g,0x885030,110,590,new Point(-10,427),new Point(38,455),new Point(73,462),new Point(140,507),
            new Point(257,485),new Point(330,454),new Point(374,449),new Point(400,428));
        using(var p=new Pen(WoodColor(0x98511f,155),1.65f)){
            p.StartCap=p.EndCap=LineCap.Round;
            foreach(var bird in new[]{new Point(80,253),new Point(53,268),new Point(101,271)}){
                int x=bird.X,y=bird.Y;
                g.DrawBezier(p,x-8,y-3,x-3,y-3,x-1,y,x,y+2);
                g.DrawBezier(p,x,y+2,x+1,y-1,x+5,y-4,x+9,y-4);
            }
        }
        using(var ripple=new Pen(WoodColor(0xb47744,75),1)){
            g.DrawArc(ripple,25,485,330,69,22,136);g.DrawArc(ripple,40,481,301,64,180,163);
            g.DrawArc(ripple,63,498,245,48,12,138);
        }
    }
    void Header(Graphics g){
        if(hover==Back)using(var path=Ui.Round(BackBox,18))
        using(var b=new SolidBrush(WoodColor(0x9f6834,26)))g.FillPath(b,path);
        using(var p=new Pen(Ink,2.2f)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            g.DrawLines(p,new[]{new Point(32,28),new Point(25,35),new Point(32,42)});
        }
        TextAt(g,"桌面",Ink,15,58,35,true);
        TextAt(g,"电子木鱼",Ink,20,195,35,true);
        WoodOval(g,0xbc7537,328,15,40,40,hover==Sound?55:24);
        var s=g.Save();g.TranslateTransform(348,35);
        using(var b=new SolidBrush(Ink))g.FillPolygon(b,new[]{new Point(-10,-3),new Point(-6,-3),new Point(-1,-8),new Point(-1,8),new Point(-6,3),new Point(-10,3)});
        using(var p=new Pen(Ink,2)){
            p.StartCap=p.EndCap=LineCap.Round;
            if(woodSound){g.DrawArc(p,-4,-5,9,10,-48,96);g.DrawArc(p,-7,-9,16,18,-48,96);}
            else{g.DrawLine(p,4,-3,10,3);g.DrawLine(p,4,3,10,-3);}
        }
        g.Restore(s);
        using(var p=new Pen(WoodColor(0xb98044,162),1)){
            g.DrawLine(p,112,115,143,115);g.DrawLine(p,247,115,278,115);
        }
        WoodOval(g,0xbe8245,142,113,4,4);WoodOval(g,0xbe8245,244,113,4,4);
        TextAt(g,"累计功德",Ochre,17,195,115,true);
        string count=merit.ToString();
        TextAt(g,count,Ink,Math.Min(62,510f/count.Length),195,169,true,"Segoe UI");
    }
    void DrawWood(Graphics g){
        long time=woodClock.ElapsedMilliseconds;
        int n=knocks.Count;
        float age=n==0?KnockLife:Math.Max(0,time-knocks[n-1]);
        float swing=0,bounce=0;
        if(woodMotion&&n>0){
            swing=age<55?age/55:Math.Max(0,1-(age-55)/155);
            if(age>=55&&age<=265)bounce=(float)(Math.Sin((age-55)*Math.PI/105)*Math.Exp(-(age-55)/110));
        }
        var s=g.Save();
        g.TranslateTransform(184,435);g.ScaleTransform(1.98f,1.98f);g.TranslateTransform(-90,-492);
        Cushion(g);
        var body=g.Save();
        g.TranslateTransform(90,523);g.ScaleTransform(1+.05f*bounce,1-.1f*bounce);g.TranslateTransform(-90,-523);
        WoodBody(g);g.Restore(body);
        Mallet(g,pressed==Fish?.25f:swing);g.Restore(s);
        float ceiling=320;
        for(int i=n-1;i>=0;i--){
            float t=Math.Max(0,(time-knocks[i])/(float)KnockLife);
            if(t>=1)continue;
            float y=woodMotion?Math.Min(ceiling,320-84*t):271;
            ceiling=y-28;
            int alpha=(int)(255*Math.Min(1,(1-t)*2)*Math.Min(1,Math.Max(0,(y-203)/22)));
            TextAt(g,"功德 +1",WoodColor(0xfff6ce,alpha),21,151,y+1,true);
            TextAt(g,"功德 +1",WoodColor(0xa53e15,alpha),21,151,y,true);
        }
    }
    public void PaintWood(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Width/390f,Height/700f);
        Landscape(g);Header(g);DrawWood(g);
        TextAt(g,"轻点木鱼，功德 +1",Ink,18,195,600,true);
        TextAt(g,woodSaveFailed?"进度未能保存到本机":"空格键敲击    ·    M "+(woodSound?"静音":"开启声音"),Ochre,14,195,639);
    }
    protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){PaintWood(e.Graphics);}
}

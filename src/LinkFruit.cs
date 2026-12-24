using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Fruit illustrations use a 64 × 64 canvas. The folder icon reuses the cherries.
static class LinkFruit {
    static Color C(int n){return Color.FromArgb(n>>16,(n>>8)&255,n&255);}
    static void Oval(Graphics g,int color,float x,float y,float w,float h){
        using(var b=new SolidBrush(C(color)))g.FillEllipse(b,x,y,w,h);
    }
    static void Poly(Graphics g,int color,params int[] xy){
        var points=new Point[xy.Length/2];
        for(int i=0;i<points.Length;i++)points[i]=new Point(xy[i*2],xy[i*2+1]);
        using(var b=new SolidBrush(C(color)))g.FillPolygon(b,points);
    }
    static void Fill(Graphics g,GraphicsPath path,int top,int bottom){
        using(var brush=new LinearGradientBrush(new Point(24,6),new Point(40,62),C(top),C(bottom)))
            g.FillPath(brush,path);
    }
    static void Leaf(Graphics g,float x,float y,float angle,float scale){
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale);
        using(var p=new GraphicsPath()){
            p.AddBezier(0,0,0,-10,12,-12,22,-6);
            p.AddBezier(22,-6,17,4,7,6,0,0);
            Fill(g,p,0x58ba51,0x107849);
        }
        Poly(g,0x20824a,0,0,18,-5,4,2);
        g.Restore(state);
    }
    static void Berry(Graphics g,float x,float y,int light,int shade,float r){
        Oval(g,shade,x-r,y-r,2*r,2*r);
        Oval(g,light,x-r,y-r,1.83f*r,1.68f*r);
        Oval(g,0xfff9f4,x-.62f*r,y-.64f*r,.47f*r,.39f*r);
    }
    static void Cherry(Graphics g){
        using(var p=new Pen(C(0x44783a),3.6f)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawBezier(p,18,41,34,29,33,13,34,8);
            g.DrawBezier(p,45,39,37,28,35,15,34,8);
        }
        Leaf(g,34,10,166,1.05f);
        Berry(g,19,44,0xfc3947,0xc31942,13);
        Berry(g,45,40,0xf62447,0xab1442,13.5f);
    }
    static void Citrus(Graphics g){
        Oval(g,0xef7314,6,6,52,52);Oval(g,0xffb223,6,5,51,51);
        Oval(g,0xfff5cc,10,9,43,43);
        var state=g.Save();g.TranslateTransform(31.5f,30.5f);
        for(int i=0;i<8;i++){
            using(var b=new SolidBrush(C(i%2==0?0xff9b15:0xffb527)))g.FillPie(b,-19,-19,38,38,3,39);
            Oval(g,0xffdb77,12,4,4,2);g.RotateTransform(45);
        }
        g.Restore(state);Oval(g,0xfff5cc,28,27,7,7);
    }
    static void Grapes(Graphics g){
        Leaf(g,33,14,173,1);
        using(var p=new Pen(C(0x855739),3.5f))g.DrawBezier(p,30,23,31,15,34,8,42,6);
        Berry(g,32,49,0x994eda,0x6121a4,9);
        Berry(g,24,37,0xb66ce3,0x6221a9,10);
        Berry(g,41,37,0x9447d0,0x5d2197,10);
        Berry(g,16,23,0xbf79e9,0x7934bc,9.5f);
        Berry(g,48,23,0x9e50dd,0x6427aa,9.5f);
        Berry(g,32,24,0xb66af0,0x7231c0,10);
    }
    static void Melon(Graphics g){
        var state=g.Save();g.TranslateTransform(32,30);g.RotateTransform(-24);
        using(var b=new SolidBrush(C(0x168655)))g.FillPie(b,-29,-31,58,58,0,180);
        using(var b=new SolidBrush(C(0xb6eb79)))g.FillPie(b,-26,-28,52,52,0,180);
        using(var b=new SolidBrush(C(0xff5160)))g.FillPie(b,-23,-25,46,46,0,180);
        for(int i=-2;i<=2;i++){
            Oval(g,0x442637,i*8,3+Math.Abs(i%2)*7,2.8f,4.5f);
        }
        g.Restore(state);
    }
    static void Pear(Graphics g){
        using(var p=new Pen(C(0x986334),4))g.DrawBezier(p,32,22,29,15,30,8,36,4);
        Leaf(g,31,12,4,.88f);
        using(var p=new GraphicsPath()){
            p.AddBezier(32,13,17,13,24,23,14,34);
            p.AddBezier(14,34,1,51,20,61,32,59);
            p.AddBezier(32,59,48,61,61,48,50,34);
            p.AddBezier(50,34,41,24,46,13,32,13);
            Fill(g,p,0xd4ed4a,0x6cb529);
        }
        Oval(g,0xf1ffad,17,36,6,9);
        Oval(g,0x539632,38,49,3,3);Oval(g,0x539632,44,44,2,2);
    }
    static void Banana(Graphics g){
        using(var p=new GraphicsPath()){
            p.AddBezier(7,41,26,47,43,34,44,12);
            p.AddLine(44,12,42,5);p.AddLine(42,5,49,4);p.AddLine(49,4,52,13);
            p.AddBezier(52,13,68,43,34,70,6,46);
            p.CloseFigure();Fill(g,p,0xffe648,0xf1a40a);
        }
        using(var p=new GraphicsPath()){
            p.AddBezier(7,41,28,45,43,31,45,14);
            p.AddBezier(45,14,48,34,35,53,7,44);Fill(g,p,0xfffa9c,0xffdc21);
        }
        Poly(g,0x876132,42,6,41,3,49,2,50,5);
        Poly(g,0x805531,10,41,8,48,4,45,5,40);
    }
    static void Strawberry(Graphics g){
        using(var p=new GraphicsPath()){
            p.AddBezier(32,16,4,7,1,33,26,56);
            p.AddBezier(26,56,30,60,34,60,38,56);
            p.AddBezier(38,56,63,33,60,7,32,16);Fill(g,p,0xff7360,0xec153b);
        }
        for(int r=0;r<4;r++)for(int j=0;j<4-r;j++)
            Oval(g,0xffed9d,15+r*5+j*10,25+r*7,2.8f,4);
        Poly(g,0x269744,32,6,37,13,50,9,43,17,48,23,36,20,32,26,27,20,15,22,21,16,14,9,27,13);
    }
    static void Blueberry(Graphics g){
        Leaf(g,32,18,-12,1.05f);
        Berry(g,21,27,0x5496ec,0x2a54b5,15);
        Berry(g,40,39,0x427be0,0x233f9b,18);
        Poly(g,0x1d3783,46,23,47,30,54,32,48,36,49,43,43,38,36,41,39,34,35,29,42,30);
    }
    static void Kiwi(Graphics g){
        Oval(g,0x996442,5,5,54,54);Oval(g,0xb5da42,8,8,48,48);
        var state=g.Save();g.TranslateTransform(32,32);
        for(int i=0;i<16;i++){
            Poly(g,0xe8f790,0,0,-2,-6,0,-20,2,-6);
            Oval(g,0x454629,1,-16+i%2*3,2.6f,4);
            g.RotateTransform(22.5f);
        }
        g.Restore(state);Oval(g,0xf9ffcf,25,23,14,18);
    }
    static void Pineapple(Graphics g){
        Poly(g,0x278852,32,32,10,11,25,16,21,5,30,11,34,2,38,12,48,5,43,18,54,13);
        Oval(g,0xe98611,13,19,38,41);Oval(g,0xffbd24,13,19,36,38);
        using(var p=new Pen(C(0xe58a11),2.4f)){
            for(int r=0;r<4;r++)for(int i=0;i<3-r%2;i++){
                int x=21+i*10+r%2*5,y=26+r*8;
                g.DrawLines(p,new[]{new Point(x-3,y),new Point(x,y+3),new Point(x+3,y)});
            }
        }
    }
    static void Peach(Graphics g){
        Leaf(g,32,15,0,1);
        using(var p=new GraphicsPath()){
            p.AddBezier(32,17,4,5,-5,42,32,58);
            p.AddBezier(32,58,69,42,61,4,32,17);Fill(g,p,0xffb198,0xf44d84);
        }
        using(var p=new Pen(C(0xe85479),2.6f))g.DrawBezier(p,32,17,42,23,42,38,34,47);
        Oval(g,0xffe6bb,14,21,8,6);
    }
    static readonly Action<Graphics>[] pictures={Cherry,Citrus,Grapes,Melon,Pear,Banana,Strawberry,Blueberry,Kiwi,Pineapple,Peach,
        delegate(Graphics g){
            var s=g.Save();g.TranslateTransform(32,32);g.RotateTransform(-38);
            Oval(g,0xffcf15,-28,-6,56,12);Oval(g,0xf2b719,-25,-19,50,39);
            Oval(g,0xffdf25,-25,-19,48,35);Oval(g,0xfff9ad,-14,-12,14,5);
            g.Restore(s);Leaf(g,47,17,-68,.72f);
        }};
    public static void Paint(Graphics g,int kind,float x,float y,float size){
        var state=g.Save();g.TranslateTransform(x-size/2,y-size/2);g.ScaleTransform(size/64,size/64);
        pictures[kind](g);g.Restore(state);
    }
}

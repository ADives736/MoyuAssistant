using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

static class SpiderArt {
    public static readonly Color Deep=C(0x093f37),Cream=C(0xfffaf0),Gold=C(0xffda83),Mint=C(0xade3ca);
    public static Color C(int n,int a=255){return CardArt.C(n,a);}
    public static void Label(Graphics g,string s,float x,float y,float size,Color c,bool bold=false,string face="Microsoft YaHei UI"){
        CardArt.Label(g,s,x,y,size,c,bold,face);
    }
    public static void Box(Graphics g,Rectangle r,int radius,Color fill,Color edge,float width=1){
        CardArt.Box(g,r,radius,fill,edge,width);
    }
    public static void Suit(Graphics g,int suit,float x,float y,float size,Color c){
        CardArt.Suit(g,suit,x,y,size,c);
    }
    public static void Icon(Graphics g){
        using(var path=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,61),C(0x18a17a),C(0x064538)))g.FillPath(b,path);
        for(int i=0;i<2;i++){
            var t=g.Save();g.TranslateTransform(i==0?23:36,30);g.RotateTransform(i==0?-16:13);
            Box(g,new Rectangle(-13,-19,26,38),4,Cream,C(0x367562));Suit(g,i==0?1:0,0,0,18,i==0?C(0xd33440):C(0x142738));
            g.Restore(t);
        }
    }
    public static void SpiderMark(Graphics g,float x,float y,float scale,Color c){
        var t=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        using(var p=new Pen(c,1.9f))using(var b=new SolidBrush(c)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            for(int i=-1;i<=1;i+=2)for(int j=0;j<4;j++){
                int q=2*j-3;
                g.DrawLines(p,new[]{new Point(i*3,j*3-3),new Point(i*(17-Math.Abs(q)*2),q*4),new Point(i*(23-Math.Abs(q)*3),q*7)});
            }
            g.FillEllipse(b,-7,-2,14,18);g.FillEllipse(b,-5,-10,10,10);
        }
        g.Restore(t);
    }
    static readonly string[] ranks={"A","2","3","4","5","6","7","8","9","10","J","Q","K"};
    public static void SmallIndex(Graphics g,int card,int x,int y,int height){
        Color ink=card/13%2==0?C(0x182b36):C(0xc23142);
        float h=Math.Max(7,height-2);
        Label(g,ranks[card%13],x+11,y+h/2,h*.85f,ink,true,"Segoe UI");
        Suit(g,card/13,x+33,y+h/2,h*.72f,ink);
    }
    static void Index(Graphics g,int card,Color ink){
        Label(g,ranks[card%13],18,15,card%13==9?19:22,ink,true,"Segoe UI");
        Suit(g,card/13,41,15,17,ink);
    }
    public static Bitmap Card(int card,int pixelWidth){
        var image=new Bitmap(pixelWidth,(int)Math.Ceiling(pixelWidth*132f/94),System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(image)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(image.Width/94f,image.Height/132f);
            var r=new Rectangle(1,1,92,130);
            if(card<0){
                Box(g,r,8,C(0x143750),C(0xd6e3d7),1.6f);
                Box(g,new Rectangle(6,6,82,120),5,C(0x174762),C(0xdcbf78));
                var t=g.Save();g.SetClip(new Rectangle(8,8,78,116));
                using(var p=new Pen(C(0x91cfd2,55),.8f)){
                    for(int j=-120;j<200;j+=12){g.DrawLine(p,j,4,j+126,130);g.DrawLine(p,j,4,j-126,130);}
                }
                g.Restore(t);
                using(var p=new Pen(Gold,1.4f))using(var b=new SolidBrush(C(0x112f46))){
                    g.FillEllipse(b,16,35,62,62);g.DrawEllipse(p,16,35,62,62);g.DrawEllipse(p,20,39,54,54);
                }
                SpiderMark(g,47,66,.94f,Gold);
                Suit(g,3,47,20,12,Gold);Suit(g,3,47,112,12,Gold);
            }else{
                var ink=card/13%2==0?C(0x182b36):C(0xc23142);
                Box(g,r,8,Cream,C(0xbfc9bb));
                Index(g,card,ink);
                var t=g.Save();g.TranslateTransform(94,132);g.RotateTransform(180);Index(g,card,ink);g.Restore(t);
                int rank=Spider.Rank(card);
                if(rank>10){
                    using(var b=new SolidBrush(C(0xc79537))){
                        g.FillPolygon(b,new[]{new Point(30,47),new Point(27,33),new Point(39,40),new Point(47,29),
                            new Point(55,40),new Point(67,33),new Point(64,47)});
                        g.FillRectangle(b,31,49,32,2);
                    }
                    Suit(g,card/13,47,78,43,ink);
                }else if(rank==1){
                    Suit(g,card/13,47,66,57,ink);
                }else{
                    int count=rank==2||rank==3?0:rank/2;
                    if(rank==8)count=3;if(rank==10)count=4;
                    for(int j=0;j<count;j++){
                        float y=38+j*56f/(count-1);
                        Suit(g,card/13,26,y,17,ink);Suit(g,card/13,68,y,17,ink);
                    }
                    int mid=rank-2*count;
                    for(int j=0;j<mid;j++){
                        float y=mid==1?66:rank<4?40+j*52f/(mid-1):50+j*32;
                        Suit(g,card/13,47,y,rank<4?22:17,ink);
                    }
                }
            }
        }
        return image;
    }
    public static Bitmap Felt(Size size){
        var image=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(image)){
            g.Clear(Deep);
            using(var p=new GraphicsPath()){
                p.AddEllipse(-size.Width/3,-size.Height/2,size.Width*5/3,size.Height*2);
                using(var b=new PathGradientBrush(p)){
                    b.CenterColor=C(0x20806a);b.SurroundColors=new[]{C(0x063d37)};g.FillRectangle(b,0,0,size.Width,size.Height);
                }
            }
            using(var pen=new Pen(C(0xffffff,5),1))for(int i=-size.Height;i<size.Width;i+=5)g.DrawLine(pen,i,0,i+size.Height,size.Height);
        }
        return image;
    }
}

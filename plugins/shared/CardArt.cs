using System.Drawing;
using System.Drawing.Drawing2D;

// Drawing primitives shared by the two card games.
static class CardArt {
    public static Color C(int n,int a=255){return Color.FromArgb(a,(n>>16)&255,(n>>8)&255,n&255);}
    public static void Label(Graphics g,string s,float x,float y,float size,Color c,bool bold=false,string face="Microsoft YaHei UI"){
        using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(s,font,b,x,y,f);
    }
    public static void Box(Graphics g,Rectangle r,int radius,Color fill,Color edge,float width=1){
        using(var path=Ui.Round(r,radius)){
            if(fill.A>0)using(var b=new SolidBrush(fill))g.FillPath(b,path);
            if(edge.A>0)using(var p=new Pen(edge,width))g.DrawPath(p,path);
        }
    }
    public static void Suit(Graphics g,int suit,float x,float y,float size,Color c){
        var t=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/40f,size/40f);
        using(var b=new SolidBrush(c))using(var path=new GraphicsPath()){
            if(suit==0||suit==1){
                if(suit==0){g.ScaleTransform(1,-.87f);g.TranslateTransform(0,4);}
                path.AddBezier(0,-10,-9,-27,-27,-12,-16,2);
                path.AddBezier(-16,2,-12,8,-4,14,0,19);
                path.AddBezier(0,19,4,14,12,8,16,2);
                path.AddBezier(16,2,27,-12,9,-27,0,-10);
                g.FillPath(b,path);
            }else if(suit==2){
                g.FillEllipse(b,-10,-19,20,21);g.FillEllipse(b,-19,-5,20,19);g.FillEllipse(b,-1,-5,20,19);
            }else g.FillPolygon(b,new[]{new Point(0,-20),new Point(16,0),new Point(0,20),new Point(-16,0)});
        }
        g.Restore(t);
        if(suit==0||suit==2){
            var u=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/40f,size/40f);
            using(var b=new SolidBrush(c))using(var p=new GraphicsPath()){
                p.AddBezier(-2,0,-2,13,-4,15,-9,19);p.AddLine(-9,19,9,19);p.AddBezier(9,19,4,15,2,13,2,0);
                g.FillPath(b,p);
            }
            g.Restore(u);
        }
    }
}

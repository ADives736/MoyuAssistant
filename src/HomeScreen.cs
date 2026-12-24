using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed partial class Launcher {
    static Color Navy=Color.FromArgb(21,57,75);
    static void Pill(Graphics g,Color color,Rectangle r,int radius){
        using(var b=new SolidBrush(color))using(var p=Ui.Round(r,radius))g.FillPath(b,p);
    }
    static void LabelAt(Graphics g,string text,Color c,float size,float x,float y,string face="Microsoft YaHei UI",bool bold=false){
        using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,f,b,new PointF(x,y),format);
    }
    static void BookIcon(Graphics g){
        using(var path=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(7,60),Color.FromArgb(59,170,255),Color.FromArgb(12,93,236))){
            b.WrapMode=WrapMode.TileFlipXY;g.FillPath(b,path);
        }
        for(int i=0;i<2;i++){
            var s=g.Save();
            if(i==1){g.TranslateTransform(60,0);g.ScaleTransform(-1,1);}
            using(var path=new GraphicsPath()){
                path.AddBezier(10,17,16,15,23,16,28.6f,20);
                path.AddLine(28.6f,20,28.6f,45);
                path.AddBezier(28.6f,45,22,41,16,40,10,42);
                path.CloseFigure();g.FillPath(Brushes.White,path);
            }
            g.Restore(s);
        }
        using(var pen=new Pen(Color.FromArgb(33,130,249),2.4f)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,18,25,18,29);g.DrawLine(pen,41,25,41,29);
        }
    }
    void Highlight(Graphics g,int key,Rectangle rect,int radius){
        if(hover==key||focusIndex==key)Pill(g,Color.FromArgb(pressed==key?115:65,255,255,255),rect,radius);
        if(focusIndex==key){
            using(var path=Ui.Round(rect,radius))
            using(var p=new Pen(Ui.Green,1.5f))g.DrawPath(p,path);
        }
    }
    static void DockIcon(Graphics g,int i,int x,int y){
        var s=g.Save();g.TranslateTransform(x,y);
        using(var p=new Pen(Navy,1.85f)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            if(i==0){
                using(var shape=Ui.Round(new Rectangle(-11,-10,22,20),5))g.DrawPath(p,shape);
                g.DrawLines(p,new Point[]{new Point(-10,6),new Point(-3,-1),new Point(1,3),new Point(5,-1),new Point(10,5)});
                g.DrawEllipse(p,2,-6,3,3);
            }else if(i==1){
                using(var shape=Ui.Round(new Rectangle(-12,-8,24,17),4))g.DrawPath(p,shape);
                for(int a=-8;a<=8;a+=4)for(int b=-4;b<=0;b+=4)g.DrawLine(p,a,b,a+.2f,b);
                g.DrawLine(p,-5,5,5,5);
            }else{
                g.DrawBezier(p,-12,0,-7,-9,6,-10,12,0);
                g.DrawBezier(p,12,0,6,10,-7,9,-12,0);
                g.DrawEllipse(p,-3.5f,-3.5f,7,7);
                using(var space=new Pen(Color.FromArgb(216,239,240),4.4f))g.DrawLine(space,-9,-10,11,10);
                g.DrawLine(p,-10,-10,10,10);
            }
        }
        g.Restore(s);
    }
    protected override void OnPaintBackground(System.Windows.Forms.PaintEventArgs e){}
    protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){
        if(surface!=null){PaintTransition(e.Graphics);return;}
        PaintHome(e.Graphics);
    }
    void PaintHome(Graphics g){
        g.DrawImageUnscaled(wallpaper,0,0);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Width/(float)W,Height/(float)H);
        var ink=theme==2?Color.White:Navy;
        Ui.Logo(g,20,16,22);
        LabelAt(g,"摸鱼助手",ink,13,78,27,"Microsoft YaHei UI",true);
        Highlight(g,ManageKey,new Rectangle(210,9,86,36),16);
        using(var pen=new Pen(ink,1.35f)){
            for(int i=0;i<3;i++)g.DrawRectangle(pen,219+i%2*8,20+i/2*8,5,5);
            g.DrawLine(pen,227,30.5f,232,30.5f);g.DrawLine(pen,229.5f,28,229.5f,33);
        }
        LabelAt(g,"应用管理",ink,12,264,27);
        Highlight(g,MinKey,new Rectangle(299,9,36,36),16);
        Highlight(g,ExitKey,new Rectangle(342,9,36,36),16);
        using(var p=new Pen(ink,1.7f)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawLine(p,311,27,323,27);g.DrawLine(p,355,22,365,32);g.DrawLine(p,355,32,365,22);
        }
        LabelAt(g,now.ToString("HH:mm"),ink,75,195,106,"Segoe UI Light");
        LabelAt(g,now.ToString("M月d日")+"  星期"+"日一二三四五六"[(int)now.DayOfWeek],ink,15,195,159);
        DrawIcons(g,false);
        if(Pages>1)LabelAt(g,"‹     "+(page+1)+" / "+Pages+"     ›",Color.White,15,195,584);
        Pill(g,Color.FromArgb(31,0,21,36),new Rectangle(26,609,338,72),26);
        Pill(g,Color.FromArgb(221,246,253,253),new Rectangle(28,604,334,72),25);
        string[] names={"换壁纸","快捷键","隐藏"};
        for(int i=0;i<3;i++){
            int x=84+111*i;
            Highlight(g,ThemeKey+i,new Rectangle(x-49,609,98,62),20);
            DockIcon(g,i,x,630);
            LabelAt(g,names[i],Navy,12,x,656);
        }
        if(folderOpen||help){
            using(var b=new SolidBrush(help?Color.FromArgb(120,4,19,36):Color.FromArgb(99,10,26,55)))g.FillRectangle(b,0,0,W,H);
            if(folderOpen)DrawFolder(g);else DrawHelp(g);
        }
        if(iconDrag!=null||landingIcon!=null)DrawHeldIcon(g);
        using(var border=Ui.Round(new Rectangle(0,0,W-1,H-1),29))
        using(var line=new Pen(Color.FromArgb(90,255,255,255),1.4f))g.DrawPath(line,border);
    }
    void DrawHelp(Graphics g){
            Pill(g,Color.FromArgb(250,253,253),new Rectangle(23,147,344,407),25);
            LabelAt(g,"常用快捷键",Navy,20,195,188,"Microsoft YaHei UI",true);
            string[,] lines={{"显示或隐藏","Alt + Q"},{"切换透明阅读","Alt + W"},{"上一页 / 下一页","Alt + ↑ / ↓"},{"文字变淡 / 变深","Alt + ← / →"},{"鼠标穿透","Alt + X"}};
            for(int i=0;i<5;i++){
                int y=237+43*i;
                LabelAt(g,lines[i,0],Navy,14,114,y);
                Pill(g,Ui.Pale,new Rectangle(219,y-14,114,28),9);
                LabelAt(g,lines[i,1],Ui.Green,13,276,y,"Segoe UI",true);
            }
            LabelAt(g,"长按拖动，叠到图标中心可建文件夹",Navy,13,195,439);
            LabelAt(g,"双击托盘小鱼可恢复窗口",Ui.Green,13,195,462);
            Pill(g,Ui.Green,new Rectangle(50,483,290,46),15);
            LabelAt(g,"知道了",Color.White,15,195,506);
    }
}

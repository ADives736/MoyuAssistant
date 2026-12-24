using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed partial class LinkWindow {
    static Color C(int rgb){return Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);}
    static readonly Color ink=C(0x143d3b),teal=C(0x087763),muted=C(0x416966),paper=C(0xf3f8ef);
    static readonly string[] levels={"轻松","标准","挑战"};
    static void Block(Graphics g,Rectangle box,int radius,Color color){
        using(var shape=Ui.Round(box,radius))using(var b=new SolidBrush(color))g.FillPath(b,shape);
    }
    static void Label(Graphics g,string text,float x,float y,float size,Color color,bool bold=false,string face="Microsoft YaHei UI"){
        using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,f,b,x,y,fmt);
    }
    public static void GameIcon(Graphics g){
        using(var shape=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,60),C(0x40cf9c),C(0x008472)))
            g.FillPath(b,shape);
        var state=g.Save();g.TranslateTransform(30,30);g.RotateTransform(-10);
        Block(g,new Rectangle(-20,-18,40,42),9,C(0x125d55));
        Block(g,new Rectangle(-20,-20,40,41),9,C(0xfffae7));
        LinkFruit.Paint(g,0,0,0,39);g.Restore(state);
    }
    void Symbol(Graphics g,int id,int x,int y,Color color){
        var state=g.Save();g.TranslateTransform(x,y);
        using(var p=new Pen(color,2)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            if(id==Hint){
                g.DrawArc(p,-6,-8,12,12,140,260);g.DrawLine(p,-5,2,-3,5);g.DrawLine(p,5,2,3,5);
                g.DrawLine(p,-2,8,2,8);
            }else if(id==Mix){
                g.DrawBezier(p,-8,-5,1,-5,-1,5,7,5);g.DrawBezier(p,-8,5,1,5,-1,-5,7,-5);
                for(int i=-5;i<=5;i+=10)g.DrawLines(p,new[]{new Point(5,i-3),new Point(8,i),new Point(5,i+3)});
            }else if(id==Pause&&paused){
                using(var b=new SolidBrush(color))g.FillPolygon(b,new[]{new Point(-5,-8),new Point(8,0),new Point(-5,8)});
            }else if(id==Pause){
                p.Width=3;g.DrawLine(p,-4,-6,-4,6);g.DrawLine(p,4,-6,4,6);
            }else if(id==Back){
                g.DrawLines(p,new[]{new Point(3,-6),new Point(-3,0),new Point(3,6)});
            }else{
                g.DrawEllipse(p,-9,-9,18,18);g.DrawLine(p,0,-5,0,0);g.DrawLine(p,0,0,4,2);
            }
        }
        g.Restore(state);
    }
    void Button(Graphics g,int id,string text,bool primary=false){
        bool disabled=Disabled(id);
        bool over=!disabled&&hot==id;
        bool icon=id==Back||id==Hint||id==Mix||id==Pause;
        Rectangle box=Box(id);
        if(over&&down==id)box.Y+=2;
        var color=primary?Color.White:disabled?C(0x829f96):ink;
        Block(g,box,11,primary?(over?C(0x065f53):teal):over?C(0xc3e4d6):C(0xe0eee5));
        int y=box.Y+box.Height/2;
        if(icon)Symbol(g,id,box.X+(id==Back?19:25),y,color);
        Label(g,text,box.X+box.Width/2+(icon?11:0),y,15,color,true);
    }
    string ElapsedText {get{return string.Format("{0:00}:{1:00}",watch.ElapsedMilliseconds/60000,watch.Elapsed.Seconds);}}
    void Header(Graphics g){
        Button(g,Back,"迷你游戏");
        LinkFruit.Paint(g,0,175,32,42);
        Label(g,"连连看",240,32,25,ink,true);
        Block(g,new Rectangle(359,11,265,44),14,C(0xe0eee5));
        for(int i=0;i<3;i++){
            Rectangle box=Box(Easy+i);
            if(level==i||hot==Easy+i)Block(g,box,10,i==level?Color.White:C(0xedf8f2));
            Label(g,levels[i],box.X+42,33,15,i==level?teal:muted,i==level);
        }
        Button(g,Restart,"新一局",true);
        Label(g,"剩余",40,88,15,muted);
        Label(g,(board.Remaining/2).ToString(),84,87,23,ink,true,"Segoe UI");
        Label(g,"对",111,88,15,muted);
        var progress=new Rectangle(134,84,118,8);
        Block(g,progress,4,C(0xd3e6dd));
        progress.Width=(int)Math.Round(progress.Width*(1-board.Remaining/(float)board.Tiles.Length));
        if(progress.Width>0)Block(g,progress,Math.Max(1,Math.Min(4,progress.Width/2)),teal);
        Symbol(g,None,292,88,muted);
        Label(g,ElapsedText,352,87,20,ink,true,"Consolas");
        Button(g,Hint,"提示");Button(g,Mix,"洗牌");Button(g,Pause,paused?"继续":"暂停");
        if(pending>=0)using(var b=new SolidBrush(Color.FromArgb(150,paper)))g.FillRectangle(b,0,0,W,120);
    }
    void DrawTiles(Graphics g){
        var frame=new Rectangle(21,122,718,566);
        using(var path=Ui.Round(frame,24))
        using(var b=new LinearGradientBrush(new Point(0,122),new Point(0,688),C(0x165954),C(0x0c423f)))
            g.FillPath(b,path);
        if(paused)return;
        for(int i=0;i<board.Tiles.Length;i++){
            var r=Box(i);
            int x=r.X+cell/2,y=r.Y+cell/2;
            if(board.Tiles[i]<0){
                using(var brush=new SolidBrush(Color.FromArgb(45,206,255,224)))g.FillEllipse(brush,x-2,y-2,4,4);
                continue;
            }
            bool chosen=selected==i,hint=i==hintA||i==hintB;
            bool over=hot==i&&!Dialog;
            int rad=cell/6;
            r.Inflate(-3,-3);
            if(over&&down==i)r.Y+=2;
            else if(over||chosen)r.Y-=2;
            Block(g,r,rad,C(0x092f31));
            r.Height-=2;
            Block(g,r,rad,chosen?C(0x2fdac7):hint?C(0xec9228):C(0xc3d6c5));
            r.Height-=3;
            Block(g,r,rad,chosen?C(0x96ffea):hint?C(0xffdd6a):over?Color.White:C(0xfffbee));
            if(chosen||hint||over){
                using(var p=Ui.Round(r,rad))using(var pen=new Pen(chosen?C(0x15dac2):hint?C(0xffb31e):C(0x8be3c2),3))
                    g.DrawPath(pen,p);
            }
            LinkFruit.Paint(g,board.Tiles[i],x,r.Y+r.Height/2f,cell*.76f);
        }
        if(route!=null)DrawRoute(g);
    }
    void DrawRoute(Graphics g){
        var points=new Point[route.Length];
        for(int i=0;i<route.Length;i++){
            // Fold the outer ring into the board's narrow margin.
            var p=route[i];
            int x=p.X<0?LeftEdge-10:p.X>=board.Cols?W-LeftEdge+10:LeftEdge+p.X*cell+cell/2;
            int y=p.Y<0?TopEdge-10:p.Y>=board.Rows?2*Middle-TopEdge+10:TopEdge+p.Y*cell+cell/2;
            points[i]=new Point(x,y);
        }
        float t=Math.Min(1,(effects.ElapsedMilliseconds-linkedAt)/310f);
        int alpha=(int)(255*Math.Min(1,2*(1-t)));
        using(var glow=new Pen(Color.FromArgb(alpha/2,C(0xffaf18)),10))
        using(var line=new Pen(Color.FromArgb(alpha,C(0xfff49c)),4)){
            glow.LineJoin=line.LineJoin=LineJoin.Round;
            g.DrawLines(glow,points);g.DrawLines(line,points);
            float r=6+18*t;
            foreach(var p in new[]{points[0],points[points.Length-1]}){
                g.DrawEllipse(line,p.X-r,p.Y-r,r*2,r*2);
                using(var brush=new SolidBrush(line.Color))g.FillEllipse(brush,p.X-5,p.Y-5,10,10);
            }
        }
    }
    void Overlay(Graphics g){
        bool ask=pending>=0;
        if(!paused)Block(g,new Rectangle(21,122,718,566),24,Color.FromArgb(160,5,39,36));
        Block(g,new Rectangle(166,Middle-113,428,230),24,C(0x163e38));
        Block(g,new Rectangle(166,Middle-118,428,230),24,paper);
        string title=ask?"开始新一局？":paused?"已暂停":"全部消除！";
        string detail=ask?"将结束当前进度，开启「"+levels[pending]+"」难度":
            paused?"还剩 "+board.Remaining/2+" 对水果，按 P 或点击下方继续":
            "用时 "+ElapsedText+"     提示 "+hints+" 次     洗牌 "+mixes+" 次";
        Label(g,title,W/2,Middle-63,26,ink,true);
        Label(g,detail,W/2,Middle-8,16,muted);
        if(ask)Button(g,Cancel,"取消");
        else if(!paused&&level<2)Button(g,Cancel,"下一关 · "+levels[level+1]);
        Button(g,Accept,ask?"开始新局":paused?"继续游戏":"再来一局",true);
    }
    protected override void Render(Graphics g){
        g.Clear(paper);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom,Zoom);
        Header(g);DrawTiles(g);
        if(Dialog)Overlay(g);
        string text=notice??"点击相同水果，连线最多拐两次，可绕外圈     ·     右键取消选择";
        if(Dialog)text=pending>=0?"Enter 确认     ·     Esc 取消":"Esc 返回迷你游戏";
        Label(g,text,W/2,712,15,notice==null?muted:teal,notice!=null);
    }
}

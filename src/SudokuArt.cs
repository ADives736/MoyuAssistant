using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed partial class SudokuWindow {
    static Color C(int rgb){return Color.FromArgb(rgb>>16,(rgb>>8)&255,rgb&255);}
    static readonly Color Ink=C(0x182e4e),Soft=C(0x526783),Blue=C(0x205ace),Purple=C(0x7045bc),
        Red=C(0xc33143),Ice=C(0xe5edfb),Paper=C(0xf5f8fe);
    static void Block(Graphics g,Rectangle r,int radius,Color color){
        using(var path=Ui.Round(r,radius))using(var b=new SolidBrush(color))g.FillPath(b,path);
    }
    static void Label(Graphics g,string s,float x,float y,float size,Color color,bool bold=false,string face="Microsoft YaHei UI"){
        using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(s,f,b,x,y,fmt);
    }
    public static void GameIcon(Graphics g){
        using(var path=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,60),C(0x5a98ff),C(0x2148c6)))
            g.FillPath(b,path);
        for(int i=0;i<9;i++){
            int x=8+i%3*15,y=8+i/3*15;
            Block(g,new Rectangle(x,y,13,13),3,i==4?C(0xffd260):Color.White);
            if(i==0||i==4||i==8)Label(g,i==0?"3":i==4?"7":"9",x+6.5f,y+5.7f,12,Ink,true,"Segoe UI");
        }
    }
    static void Symbol(Graphics g,int id,float x,float y,Color color,bool resume=false){
        var state=g.Save();g.TranslateTransform(x,y);
        using(var p=new Pen(color,2)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            switch(id){
                case Back:g.DrawLines(p,new[]{new Point(3,-6),new Point(-3,0),new Point(3,6)});break;
                case New:g.DrawLine(p,0,-7,0,7);g.DrawLine(p,-7,0,7,0);break;
                case Pause:
                    if(resume)using(var b=new SolidBrush(color))g.FillPolygon(b,new[]{new Point(-5,-8),new Point(8,0),new Point(-5,8)});
                    else {p.Width=3;g.DrawLine(p,-4,-6,-4,6);g.DrawLine(p,4,-6,4,6);}
                    break;
                case Pencil:
                    g.DrawPolygon(p,new[]{new Point(-8,8),new Point(-7,3),new Point(4,-8),new Point(8,-4),new Point(-3,7)});
                    g.DrawLine(p,1,-5,5,-1);break;
                case Erase:
                    g.DrawPolygon(p,new[]{new Point(-8,2),new Point(1,-8),new Point(9,-1),new Point(2,7),new Point(-3,7)});
                    g.DrawLine(p,-4,-2,3,5);g.DrawLine(p,1,7,9,7);break;
                case Undo:
                    g.DrawLines(p,new[]{new Point(-3,-8),new Point(-8,-3),new Point(-3,2)});
                    g.DrawLine(p,-8,-3,3,-3);g.DrawArc(p,-2,-3,10,10,-90,180);g.DrawLine(p,3,7,-4,7);break;
                case Hint:
                    g.DrawArc(p,-6,-9,12,12,140,260);g.DrawLine(p,-5,1,-3,5);g.DrawLine(p,5,1,3,5);g.DrawLine(p,-2,8,2,8);break;
                case CheckBoard:
                    g.DrawEllipse(p,-9,-9,18,18);
                    g.DrawLines(p,new[]{new Point(-4,0),new Point(-1,3),new Point(5,-3)});break;
                default:
                    g.DrawEllipse(p,-10,-10,20,20);g.DrawLine(p,0,-6,0,0);g.DrawLine(p,0,0,5,3);break;
            }
        }
        g.Restore(state);
    }
    void Button(Graphics g,int id,string text,bool primary=false){
        var r=Box(id);
        bool enabled=Available(id),over=hot==id&&enabled,icon=id!=Cancel&&id!=Accept;
        if(over&&down==id)r.Y+=2;
        var fill=over?C(0xd3e2fb):Ice;
        if(primary)fill=over?C(0x1543a4):Blue;
        if(id==Pencil&&pencil)fill=Purple;
        var fg=!enabled?C(0x8a9bb7):primary||id==Pencil&&pencil?Color.White:id==CheckBoard?Blue:Ink;
        if(id!=Back||over)Block(g,r,12,fill);
        int x=r.X+r.Width/2,y=r.Y+r.Height/2;
        if(icon)Symbol(g,id,x-(id==Back||id==CheckBoard?37:id==New?29:24),y,fg,id==Pause&&paused);
        Label(g,text,x+(icon?12:0),y,16,fg,true);
    }
    void Header(Graphics g){
        Button(g,Back,"迷你游戏");
        var state=g.Save();g.TranslateTransform(171,21);g.ScaleTransform(.6f,.6f);GameIcon(g);g.Restore(state);
        Label(g,"数独",250,38,26,Ink,true);
        Block(g,new Rectangle(377,16,292,46),15,Ice);
        for(int i=0;i<3;i++){
            Rectangle r=Box(Easy+i);bool active=i==game.Level;
            if(active||hot==Easy+i)Block(g,r,11,active?Color.White:Paper);
            Label(g,Levels[i],r.X+47,39,16,active?Blue:Soft,active);
        }
        Button(g,New,"新一局",true);
    }
    void DrawGrid(Graphics g){
        g.FillRectangle(Brushes.White,X0,Y0,Cell*9,Cell*9);
        int sel=game.Selected,digit=game.Values[sel];
        bool done=game.Complete;
        if(!paused){
            for(int i=0;i<81;i++){
                Rectangle r=Box(i);int value=game.Values[i];
                bool given=game.Given[i]!=0,repeat=game.Conflict(i);
                bool error=!given&&(repeat||checking&&game.Wrong(i));
                Color bg=Color.White;
                if(!done){
                    if(SudokuGame.Related(sel,i))bg=C(0xedf3ff);
                    if(digit!=0&&value==digit)bg=C(0xcfe1ff);
                    if(hot==i)bg=C(0xddeaff);
                    if(i==sel)bg=pencil?C(0xe7dafa):C(0xbcd7ff);
                    if(error||repeat)bg=C(0xffe2e3);
                }
                using(var b=new SolidBrush(bg))g.FillRectangle(b,r);
                if(value!=0){
                    Label(g,value.ToString(),r.X+30,r.Y+28,34,error?Red:given?Ink:Blue,given,"Segoe UI");
                }else if(game.Notes[i]!=0){
                    for(int n=1;n<=9;n++)if((game.Notes[i]&(1<<n))!=0){
                        int x=r.X+12+18*((n-1)%3),y=r.Y+11+18*((n-1)/3);
                        Label(g,n.ToString(),x,y,16,Purple,true,"Segoe UI");
                    }
                }
            }
        }
        using(var thin=new Pen(C(0xacbdd4),1))
        using(var thick=new Pen(C(0x304b70),2.6f)){
            for(int n=0;n<=9;n++){
                Pen p=n%3==0?thick:thin;
                g.DrawLine(p,X0+n*Cell,Y0,X0+n*Cell,Y0+9*Cell);
                g.DrawLine(p,X0,Y0+n*Cell,X0+9*Cell,Y0+n*Cell);
            }
        }
        if(!paused&&!done){
            var r=Box(sel);r.Inflate(-2,-2);
            using(var pen=new Pen(pencil?Purple:Blue,3))g.DrawRectangle(pen,r);
        }
    }
    string TimeText {
        get{
            long s=Millis/1000;
            return s<3600?string.Format("{0:00}:{1:00}",s/60,s%60):string.Format("{0}:{1:00}:{2:00}",s/3600,s/60%60,s%60);
        }
    }
    void Sidebar(Graphics g){
        Symbol(g,None,612,114,Soft);
        Label(g,TimeText,683,113,Millis>=3600000?19:26,Ink,true,"Consolas");
        Button(g,Pause,paused?"继续":"暂停");
        int empty=game.Missing;
        Label(g,"剩余 "+empty+" 格",635,159,15,Soft);
        Label(g,"提示 "+game.Hints+" 次",794,159,15,Soft);
        Block(g,new Rectangle(598,181,234,7),3,C(0xdbe5f4));
        int progress=(int)Math.Round(234*(81-empty)/81.0);
        Block(g,new Rectangle(598,181,progress,7),3,Blue);
        int[] counts=new int[10];foreach(int v in game.Values)counts[v]++;
        for(int n=1;n<=9;n++){
            int id=Digit+n-1;
            var r=Box(id);bool over=id==hot&&Available(id);
            bool marked=!Dialog&&!game.Complete&&(pencil?(game.Notes[game.Selected]&(1<<n))!=0:game.Values[game.Selected]==n);
            if(over&&down==id)r.Y+=2;
            Color accent=pencil?Purple:Blue;
            Block(g,r,13,marked?accent:over?C(0xd4e3ff):Color.White);
            if(!marked)using(var path=Ui.Round(r,13))using(var p=new Pen(C(0xd6e1f2),1.4f))g.DrawPath(p,path);
            int x=r.X+36;
            Label(g,n.ToString(),x,r.Y+25,30,marked?Color.White:counts[n]>=9?C(0x8498b6):accent,true,"Segoe UI");
            int remaining=9-counts[n];
            Label(g,remaining<0?"超出":remaining==0?"已满":"余 "+remaining,x,r.Y+52,12,marked?Color.White:remaining<0?Red:Soft);
        }
        Button(g,Pencil,"笔记");Button(g,Erase,"擦除");
        Button(g,Undo,"撤销");Button(g,Hint,"提示");Button(g,CheckBoard,"检查答案");
    }
    void Overlay(Graphics g){
        bool ask=pending>=0;
        using(var b=new SolidBrush(Color.FromArgb(144,16,35,69))){
            if(ask)g.FillRectangle(b,0,0,W,H);
            else g.FillRectangle(b,X0-3,Y0-3,W-X0*2+6,Cell*9+6);
        }
        Block(g,new Rectangle(W/2-213,H/2-111,426,232),22,Color.FromArgb(60,0,17,45));
        Block(g,new Rectangle(W/2-213,H/2-117,426,232),22,Color.White);
        string title=ask?"开始新一局？":paused?"已暂停":"全部正确！";
        string line=ask?"当前进度将被替换，开始「"+Levels[pending]+"」新题":
            paused?Levels[game.Level]+"   ·   剩余 "+game.Missing+" 格   ·   用时 "+TimeText:
            Levels[game.Level]+"   ·   用时 "+TimeText+"   ·   提示 "+game.Hints+" 次";
        Label(g,title,W/2,H/2-61,26,Ink,true);
        Label(g,line,W/2,H/2-7,16,Soft);
        if(ask||celebrate)Button(g,Cancel,ask?"取消":"查看棋盘");
        Button(g,Accept,ask?"开始新题":paused?"继续游戏":"再来一局",true);
    }
    protected override void Render(Graphics g){
        g.Clear(Paper);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom,Zoom);
        Header(g);DrawGrid(g);Sidebar(g);
        if(Dialog)Overlay(g);
        string help=notice??(pencil?"笔记模式  ·  再按同一数字可取消标记，按 N 返回填数":
            "每行、每列、每个九宫格都要填入 1–9，不能重复     ·     N 笔记     Ctrl + Z 撤销");
        if(game.Complete)help="本题已完成，可点击「新一局」继续";
        if(paused)help="按 P 继续游戏     ·     Esc 返回迷你游戏";
        if(pending>=0)help="Enter 开始新题     ·     Esc 取消";
        Label(g,failed?"存档写入失败，仍可继续本局":help,W/2,658,15,
            failed?Red:pending>=0?Color.White:notice!=null?Blue:pencil?Purple:Soft);
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed partial class XiangqiWindow {
    static Color Hex(int n){return Color.FromArgb(n>>16,(n>>8)&255,n&255);}
    static readonly Color Pine=Hex(0x132f2c),Cream=Hex(0xfff2d2),Gold=Hex(0xf1c384),
        Sage=Hex(0xb2c9ba),GridInk=Hex(0x75401d),RedInk=Hex(0xb52619),BlackInk=Hex(0x222e30);
    static void TextAt(Graphics g,string s,float x,float y,float size,Color color,bool bold=false,string face="Microsoft YaHei UI"){
        using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
        using(var b=new SolidBrush(color))g.DrawString(s,font,b,x,y,format);
    }
    static void Panel(Graphics g,Rectangle r,int radius,Color color){
        using(var shape=Ui.Round(r,radius))using(var b=new SolidBrush(color))g.FillPath(b,shape);
    }
    static void Disk(Graphics g,int x,int y,int radius,Color color){
        using(var b=new SolidBrush(color))g.FillEllipse(b,x-radius,y-radius,radius*2,radius*2);
    }
    static void StoneBack(Graphics g,bool red){
        using(var b=new LinearGradientBrush(new Point(-8,-25),new Point(8,24),
            red?Hex(0xc74631):Hex(0x435352),red?Hex(0x7e211a):Hex(0x172a2c)))
            g.FillEllipse(b,-25,-26,50,50);
        g.TranslateTransform(0,-1);
        using(var rim=new Pen(Gold,1.3f))
        using(var ornament=new Pen(Color.FromArgb(195,Gold),1.4f)){
            g.DrawEllipse(rim,-21,-21,42,42);
            for(int i=0;i<8;i++){
                g.DrawLines(ornament,new[]{new Point(-6,-8),new Point(0,-16),new Point(6,-8)});
                g.RotateTransform(45);
            }
            g.DrawEllipse(rim,-6,-6,12,12);
            Disk(g,0,0,2,Gold);
        }
    }
    static void Stone(Graphics g,int piece,float x,float y,float scale){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        Color ink=piece>0?RedInk:BlackInk;
        Disk(g,1,4,28,Color.FromArgb(76,58,26,6));
        Disk(g,0,2,27,Hex(0x804117));
        Disk(g,0,1,27,Hex(0xc98742));
        using(var b=new LinearGradientBrush(new Point(-7,-28),new Point(8,27),Hex(0xfff5cd),Hex(0xf1be70)))
            g.FillEllipse(b,-27,-28,54,54);
        if(XiangqiRules.Covered(piece)){StoneBack(g,piece>0);g.Restore(state);return;}
        using(var p=new Pen(ink,1.6f))g.DrawEllipse(p,-23,-24,46,46);
        using(var p=new Pen(Color.FromArgb(148,ink),.8f))g.DrawEllipse(p,-20.5f,-21.5f,41,41);
        TextAt(g,XiangqiMatch.Glyph(piece),0,3,32,ink,true,"KaiTi");
        g.Restore(state);
    }
    public static void GameIcon(Graphics g){
        using(var p=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,60),Hex(0xbc4a38),Hex(0x771c1b)))g.FillPath(b,p);
        using(var p=new Pen(Color.FromArgb(105,Gold),1.4f)){
            g.DrawLine(p,30,2,30,58);g.DrawLine(p,2,30,58,30);
        }
        Stone(g,1,30,29,.86f);
    }
    static void Mark(Graphics g,Pen pen,int file,int rank){
        int x=X0+file*Grid,y=Y0+rank*Grid;
        for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2){
            if(file+dx<0||file+dx>8)continue;
            g.DrawLines(pen,new[]{new Point(x+dx*13,y+dy*5),new Point(x+dx*5,y+dy*5),new Point(x+dx*5,y+dy*13)});
        }
    }
    void DrawGrid(Graphics g){
        Panel(g,new Rectangle(12,9,608,700),20,Hex(0x66381f));
        Panel(g,new Rectangle(14,10,604,695),18,Hex(0xb3733d));
        using(var path=Ui.Round(new Rectangle(18,14,596,688),15))
        using(var fill=new LinearGradientBrush(new Point(0,0),new Point(180,H+110),Hex(0xffdf9d),Hex(0xe7a95f))){
            g.FillPath(fill,path);
            var state=g.Save();g.SetClip(path,CombineMode.Intersect);
            var rng=new Random(517);
            using(var p=new Pen(Color.FromArgb(15,135,75,18),1))
            using(var shine=new Pen(Color.FromArgb(34,255,244,182),1)){
                for(int i=0;i<195;i++){
                    int y=rng.Next(14,702);
                    g.DrawBezier(i%3==0?shine:p,18,y,204,y+rng.Next(-10,10),412,y+rng.Next(-9,10),614,y+rng.Next(-3,4));
                }
            }
            g.Restore(state);
        }
        using(var edge=new Pen(GridInk,2.4f))g.DrawRectangle(edge,X0-5,Y0-5,8*Grid+10,9*Grid+10);
        using(var p=new Pen(GridInk,1.45f)){
            for(int y=0;y<=9;y++)g.DrawLine(p,X0,Y0+y*Grid,X0+8*Grid,Y0+y*Grid);
            for(int x=0;x<=8;x++){
                int px=X0+x*Grid;
                g.DrawLine(p,px,Y0,px,Y0+(x==0||x==8?5:4)*Grid);
                g.DrawLine(p,px,Y0+5*Grid,px,Y0+9*Grid);
                int file=playerRed?x:8-x;
                TextAt(g,XiangqiMatch.FileName(file,!playerRed),px,30,15,GridInk,true);
                TextAt(g,XiangqiMatch.FileName(file,playerRed),px,687,16,GridInk,true);
            }
            foreach(int rank in new[]{0,7}){
                int top=Y0+rank*Grid;
                g.DrawLine(p,X0+3*Grid,top,X0+5*Grid,top+2*Grid);
                g.DrawLine(p,X0+5*Grid,top,X0+3*Grid,top+2*Grid);
            }
            for(int file=0;file<=8;file+=2){Mark(g,p,file,3);Mark(g,p,file,6);}
            foreach(int file in new[]{1,7}){Mark(g,p,file,2);Mark(g,p,file,7);}
        }
        TextAt(g,"楚  河",188,363,36,GridInk,true,"KaiTi");
        TextAt(g,"汉  界",444,363,36,GridInk,true,"KaiTi");
    }
    static void Brackets(Graphics g,Point c,Color color){
        using(var pen=new Pen(color,3.4f)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2)
                g.DrawLines(pen,new[]{new Point(c.X+dx*17,c.Y+dy*27),new Point(c.X+dx*27,c.Y+dy*27),new Point(c.X+dx*27,c.Y+dy*17)});
        }
    }
    void DrawPosition(Graphics g){
        var last=game.Steps.Count>0?game.Steps[game.Steps.Count-1]:null;
        bool moving=last!=null&&motion.IsRunning;
        var green=Hex(0x007856);
        if(last!=null){
            Point origin=Center(last.Move.From);
            using(var p=new Pen(Hex(0x306788),3))g.DrawEllipse(p,origin.X-10,origin.Y-10,20,20);
            if(!moving)Brackets(g,Center(last.Move.To),Hex(0x306788));
        }
        for(int i=0;i<90;i++){
            int piece=game.Board[i];
            if(moving&&motion.ElapsedMilliseconds<TravelMs&&i==last.Move.To)piece=last.Taken;
            else if(moving&&i==last.Move.To)continue;
            if(piece==0)continue;
            var pt=Center(i);
            if(game.Check&&piece==(game.Red?1:-1))Disk(g,pt.X,pt.Y,32,Hex(0xe43f2c));
            if(i==selected)Disk(g,pt.X,pt.Y,32,green);
            Stone(g,piece,pt.X,pt.Y,i==selected?1.04f:1);
        }
        if(moving){
            Point a=Center(last.Move.From),b=Center(last.Move.To);
            float t=Math.Min(1,motion.ElapsedMilliseconds/(float)TravelMs);t=t*t*(3-2*t);
            float flip=Revealing?Math.Min(1,Math.Max(0,(motion.ElapsedMilliseconds-TravelMs)/(float)FlipMs)):0;
            int piece=flip<.5f?last.Before[last.Move.From]:last.Revealed;
            var state=g.Save();g.TranslateTransform(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);
            g.ScaleTransform(Math.Max(.04f,Math.Abs((float)Math.Cos(flip*Math.PI))),1);
            Stone(g,piece,0,0,1.04f);
            g.Restore(state);
        }
        if(selected>=0){
            foreach(var m in game.Legal){
                if(m.From!=selected)continue;
                Point c=Center(m.To);
                if(game.Board[m.To]==0){
                    Disk(g,c.X,c.Y,10,Cream);Disk(g,c.X,c.Y,8,green);
                }else Brackets(g,c,green);
            }
        }
        if(advice.HasValue){
            Point start=Center(advice.Value.From),end=Center(advice.Value.To);
            float dx=end.X-start.X,dy=end.Y-start.Y;
            float length=(float)Math.Sqrt(dx*dx+dy*dy);
            dx/=length;dy/=length;
            using(var p=new Pen(Color.FromArgb(215,green),5)){
                p.StartCap=LineCap.Round;p.EndCap=LineCap.ArrowAnchor;
                float inset=game.Board[advice.Value.To]==0?10:26;
                g.DrawLine(p,start.X+dx*25,start.Y+dy*25,end.X-dx*inset,end.Y-dy*inset);
            }
        }
        if(hot>=0&&MyTurn&&!setup&&hot!=selected)Brackets(g,Center(hot),Color.FromArgb(190,green));
    }
    void Button(Graphics g,int id,string label,bool active=false){
        var r=Box(id);
        bool enabled=EnabledButton(id),over=hot==id&&enabled;
        if(over&&down==id)r.Y+=2;
        Color fill=active?(over?Cream:Gold):over?Hex(0x39645a):Hex(0x264b44);
        if(id!=Back||over)Panel(g,r,11,fill);
        TextAt(g,label,r.X+r.Width/2,r.Y+r.Height/2,16,active?Pine:enabled?Cream:Hex(0x8ba49a),true);
    }
    string MoveDetail(XiangqiMatch.Step step){
        if(motion.IsRunning&&step==game.Steps[game.Steps.Count-1]&&motion.ElapsedMilliseconds<TravelMs+FlipMs/2)
            return "";
        string detail=step.Revealed==0?"":"揭"+XiangqiMatch.Glyph(step.Revealed);
        if(step.Taken!=0){
            int taken=game.CaptureFor(step,playerRed);
            if(detail!="")detail+=" · ";
            detail+="吃"+(XiangqiRules.Covered(taken)?"暗":XiangqiMatch.Glyph(taken));
        }
        return detail;
    }
    void HistoryEntry(Graphics g,int index,int x,int y){
        if(index>=game.Steps.Count)return;
        var step=game.Steps[index];
        TextAt(g,step.Name,x,y,15,index%2==0?Hex(0xffac8d):Cream);
        if(game.Jieqi)TextAt(g,MoveDetail(step),x,y+19,13,Sage);
    }
    void History(Graphics g){
        Panel(g,new Rectangle(640,195,234,317),15,Hex(0x0f2524));
        TextAt(g,"棋谱",672,220,15,Sage,true);
        TextAt(g,"红方",738,220,15,Hex(0xff947b),true);
        TextAt(g,"黑方",823,220,15,Cream,true);
        using(var p=new Pen(Hex(0x31534a)))g.DrawLine(p,655,241,859,241);
        int first=MaxScroll-scroll;
        if(game.Steps.Count==0){
            if(game.Jieqi){
                TextAt(g,"揭棋",757,298,24,Gold,true,"KaiTi");
                TextAt(g,"暗子首步按原位走，落子翻开",757,345,14,Cream);
                TextAt(g,"明士可出宫，明象可过河",757,378,14,Cream);
                TextAt(g,"吃到暗子，只有你能看见它",757,411,14,Cream);
                TextAt(g,"选中暗子可查看首步走法",757,471,13,Sage);
            }else{
                TextAt(g,"红方先行",757,357,22,Gold,true,"KaiTi");
                TextAt(g,"落子后在此显示棋谱",757,393,14,Sage);
            }
        }
        for(int i=0;i<HistoryRows;i++){
            int n=first+i,y=263+i*(game.Jieqi?47:30);
            if(2*n>=game.Steps.Count)break;
            if(2*n+2>=game.Steps.Count)Panel(g,new Rectangle(648,y-14,218,game.Jieqi?45:28),7,Hex(0x244940));
            TextAt(g,(n+1).ToString(),670,y,14,Sage);
            HistoryEntry(g,2*n,738,y);HistoryEntry(g,2*n+1,823,y);
        }
        if(MaxScroll>0)TextAt(g,"滚轮查看棋谱",757,493,12,Sage);
    }
    void Sidebar(Graphics g){
        Button(g,Back,"‹  迷你游戏");
        TextAt(g,(game.Jieqi?"揭棋":"明棋")+" · "+Levels[level],826,40,15,Gold,true);
        using(var p=new Pen(Hex(0x39564b)))g.DrawLine(p,640,73,874,73);
        string title=game.Result??(MyTurn?(game.Check?"被将军，请应将":"轮到你走"):game.Check?"将军！":"电脑思考中");
        string subtitle=game.Over?"可悔棋或开始新一局":
            message??(advice.HasValue?"建议走 "+game.Notation(advice.Value):
            !MyTurn?"请稍候":search!=null?"正在计算提示…":
            selected>=0&&XiangqiRules.Covered(game.Board[selected])?"这枚暗子首步按「"+XiangqiMatch.Glyph(game.Board[selected])+"」走":
            selected>=0?"绿点可走，绿框可吃":"点击己方棋子查看走法");
        if(!game.Over)Stone(g,game.Red?1:-1,668,118,.78f);
        TextAt(g,title,game.Over?757:785,117,game.Over?20:21,game.Check?Hex(0xffad88):Cream,true);
        TextAt(g,subtitle,757,165,15,Sage);
        History(g);
        Button(g,Undo,"悔棋");Button(g,Hint,"提示");Button(g,New,"新一局  ·  明棋 / 揭棋",true);
        TextAt(g,playerRed?"你执红  ·  电脑执黑":"你执黑  ·  电脑执红",757,676,15,Sage);
    }
    void SetupPanel(Graphics g){
        using(var b=new SolidBrush(Color.FromArgb(160,5,18,14)))g.FillRectangle(b,0,0,W,H);
        Panel(g,new Rectangle(226,95,444,520),21,Pine);
        TextAt(g,"新一局",448,138,26,Cream,true);
        Button(g,Classic,"明棋",!pickJieqi);Button(g,CoveredMode,"揭棋",pickJieqi);
        TextAt(g,pickJieqi?"只亮将帅，暗子按原位走第一步，落子后翻开":"双方棋子全部明置，按传统象棋规则走棋",448,252,15,Cream);
        TextAt(g,pickJieqi?"明士可出宫，明象可过河，暗子被吃仅吃方可见":"士不出九宫，象不过河，红方先行",448,279,14,Sage);
        TextAt(g,"选择执子方",448,326,15,Sage);
        Button(g,PlayRed,"执红先手",pickRed);Button(g,PlayBlack,"执黑后手",!pickRed);
        TextAt(g,"电脑难度",448,421,15,Sage);
        for(int i=0;i<3;i++)Button(g,Easy+i,Levels[i],pickLevel==i);
        if(game.Steps.Count!=0)TextAt(g,"开始后将替换当前对局",448,514,13,Sage);
        Button(g,Cancel,"取消");Button(g,Start,pickJieqi?"开始揭棋":"开始明棋",true);
    }
    protected override void Render(Graphics g){
        g.Clear(Pine);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom,Zoom);
        DrawGrid(g);DrawPosition(g);Sidebar(g);
        if(setup)SetupPanel(g);
    }
}

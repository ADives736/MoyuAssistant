using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using A=CardArt;

sealed partial class LandlordWindow {
    static readonly Color Ink=A.C(0x102d37),Gold=A.C(0xffda86),Paper=A.C(0xfffcf3),Sea=A.C(0xb4e4d6),
        Red=A.C(0xcf3642),Blue=A.C(0x1c3043),None=Color.Transparent;
    static void Fill(Graphics g,Color c,int x,int y,int w,int h){
        using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
    }
    static void Oval(Graphics g,Color c,int x,int y,int w,int h){
        using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,w,h);
    }
    static void Poly(Graphics g,Color c,params int[] xy){
        var points=new Point[xy.Length/2];
        for(int i=0;i<points.Length;i++)points[i]=new Point(xy[i*2],xy[i*2+1]);
        using(var b=new SolidBrush(c))g.FillPolygon(b,points);
    }
    static void Crown(Graphics g,float x,float y,float scale,Color c){
        var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        Poly(g,c,-19,-8,-8,-1,0,-14,8,-1,19,-8,15,8,-15,8);
        A.Box(g,new Rectangle(-15,10,30,4),2,c,None);
        Oval(g,c,-22,-12,6,6);Oval(g,c,16,-12,6,6);Oval(g,c,-3,-17,6,6);
        g.Restore(s);
    }
    public static void GameIcon(Graphics g){
        using(var path=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var brush=new LinearGradientBrush(new Point(0,0),new Point(12,61),A.C(0xff874a),A.C(0xc62337)))g.FillPath(brush,path);
        for(int i=-1;i<=1;i++){
            var s=g.Save();g.TranslateTransform(30,51);g.RotateTransform(i*23);
            A.Box(g,new Rectangle(-11,-31,22,32),4,Paper,A.C(0xb33f2a));
            A.Suit(g,i+1,0,-15,15,i==0?Red:Blue);g.Restore(s);
        }
        Crown(g,30,13,.65f,Gold);
    }
    static void Cat(Graphics g,int x,int y,bool ginger,bool turn,bool owner){
        var s=g.Save();g.TranslateTransform(x,y);
        Color fur=ginger?A.C(0xffb04b):A.C(0x889eb8),patch=ginger?A.C(0xe97835):A.C(0x465e77);
        if(turn)Oval(g,A.C(0xffd478,53),-63,-63,126,126);
        Oval(g,turn?Gold:A.C(0x83bfb5),-56,-56,112,112);
        Oval(g,Ink,-53,-53,106,106);
        Oval(g,ginger?A.C(0xffe3a7):A.C(0xc6e5f1),-48,-48,96,96);
        Oval(g,ginger?Red:A.C(0x186b83),-29,22,58,27);
        for(int i=-1;i<=1;i+=2){
            Poly(g,fur,39*i,-8,34*i,-39,8*i,-23);
            Poly(g,A.C(0xe28272),33*i,-13,31*i,-31,16*i,-20);
        }
        Oval(g,fur,-40,-26,80,62);
        for(int i=-1;i<=1;i++)Poly(g,patch,i*10-4,-24+Math.Abs(i)*2,i*10+4,-24+Math.Abs(i)*2,i*9,-12);
        Oval(g,Paper,-28,6,56,28);
        for(int i=-1;i<=1;i+=2){
            Oval(g,Blue,i*16-4,-4,8,11);Oval(g,Paper,i*16-2,-3,3,4);
            Oval(g,A.C(0xf28475),i*26-6,8,12,5);
            using(var p=new Pen(Blue,2)){
                g.DrawArc(p,i*5-5,8,10,9,0,180);
                g.DrawLine(p,i*31,7,i*44,4);g.DrawLine(p,i*31,12,i*43,15);
            }
        }
        Poly(g,Blue,-5,6,5,6,0,11);
        if(owner){Crown(g,0,-48,.96f,Gold);A.Suit(g,3,0,-46,9,Red);}
        g.Restore(s);
    }
    void DrawSeat(Graphics g,int p,int x){
        bool turn=!dealing&&game.Turn==p&&!game.Over,owner=game.Owner==p;
        Cat(g,x+Shake(p),195,p==1,turn,owner);
        A.Label(g,names[p],x,276,21,Paper,true);
        A.Box(g,new Rectangle(x-70,299,140,36),18,A.C(0x062a30,180),turn?Gold:None);
        A.Label(g,Role(p),x-32,317,16,owner?Gold:Sea,true);
        Fill(g,A.C(0xbde7cf,88),x,309,1,16);
        A.Label(g,Received(p)+" 张",x+34,317,16,Paper,true);
        string status=turn?(game.Bidding?"叫分中…":"思考中…"):game.Bidding?game.Status[p]??"":"";
        A.Label(g,status,x,361,18,turn?Gold:Sea,true);
        if(!dealing)DrawInteractions(g,p);
    }
    string Role(int p){return game.Bidding?"电脑":game.Owner==p?"地主":"农民";}
    static readonly Color Violet=A.C(0x7541ad),Lilac=A.C(0xe1c2ff);
    void DrawFace(Graphics g,int card,int x,int y,int w,int h,bool mark=false,bool hot=false,bool overlapped=false,int represented=-1){
        bool big=w>=90,mini=w<55;
        bool wild=card>=0&&Landlord.Rank(card)==game.WildRank;
        Rectangle rect=new Rectangle(x,y,w,h);
        A.Box(g,new Rectangle(x+1,y+4,w,h),7,A.C(0x041d25,80),None);
        A.Box(g,rect,7,card<0?A.C(0xb43d38):mark?A.C(0xffefb9):wild?A.C(0xf2e7ff):hot?A.C(0xe0fff5):Paper,
            mark?Gold:wild?Lilac:card<0?Gold:A.C(0x9aaab0),mark?3:1);
        if(card<0){
            A.Box(g,new Rectangle(x+4,y+4,w-8,h-8),4,None,A.C(0xffcb85));
            for(int i=-1;i<=1;i++)for(int j=-2;j<=2;j++)A.Suit(g,3,x+w/2+i*11,y+h/2+j*11,9,A.C(0xffda86,100));
            Oval(g,A.C(0x9f2d2c),x+w/2-15,y+h/2-15,30,30);Crown(g,x+w/2,y+h/2,.57f,Gold);
            return;
        }
        int r=represented<0?Landlord.Rank(card):represented,suit=card%4;
        var ink=(r==14||r<13&&suit%2==1)?Red:Blue;
        int cx=x+(big?22:mini?13:15),cy=y+(big?24:mini?16:18);
        if(r>=13){
            int size=big?24:mini?17:19;
            A.Label(g,Landlord.Faces[r],cx,cy,size,ink,true);
            A.Label(g,"王",cx,cy+size+2,size,ink,true);
            if(!overlapped)Crown(g,x+w*2/3,y+h*2/3,big?1f:mini?.45f:.53f,ink);
        }else{
            A.Label(g,Landlord.Faces[r],cx,cy,big?(r==7?30:35):mini?(r==7?18:22):(r==7?21:25),wild?Violet:ink,true,"Arial");
            if(!wild||big)A.Suit(g,suit,cx,cy+(big?34:mini?22:24),big?26:mini?16:18,ink);
            if(!overlapped)A.Suit(g,suit,x+w*2/3,y+h*2/3,big?46:mini?19:26,ink);
            if(wild){
                int size=big?30:20,top=big?y+79:y+28;
                A.Box(g,new Rectangle(cx-size/2,top,size,size),big?9:6,Violet,None);
                A.Label(g,"癞",cx,top+size/2,big?19:14,Paper,true);
            }
        }
        if(mark)A.Suit(g,3,x+22,y+h-19,15,A.C(0xe4a133));
    }
    void TableSurface(Graphics g){
        if(table==null){
            table=new Bitmap(Math.Max(1,(int)(W*Fit)),Math.Max(1,(int)(H*Fit)));
            using(var b=Graphics.FromImage(table)){
                b.ScaleTransform(table.Width/(float)W,table.Height/(float)H);
                b.SmoothingMode=SmoothingMode.AntiAlias;
                b.Clear(Ink);
                using(var path=new GraphicsPath()){
                    path.AddEllipse(-125,-48,1350,730);
                    using(var brush=new PathGradientBrush(path)){
                        brush.CenterColor=A.C(0x267d70);brush.SurroundColors=new[]{A.C(0x0c4345)};
                        b.FillPath(brush,path);
                    }
                    using(var pen=new Pen(A.C(0xceaa61),3))b.DrawPath(pen,path);
                    using(var pen=new Pen(A.C(0xe0c782,126),1))b.DrawEllipse(pen,-115,-38,1330,710);
                }
                using(var pen=new Pen(A.C(0xffffff,5),1))for(int i=-H;i<W;i+=5)b.DrawLine(pen,i,0,i+H,H);
                Fill(b,A.C(0x092833,220),0,0,W,70);Fill(b,A.C(0xffd787,115),0,69,W,1);
                Fill(b,A.C(0x082733,242),0,633,W,67);
            }
        }
        g.DrawImage(table,0,0,W,H);
    }
    void DrawButton(Graphics g,int id,string caption=null){
        var r=ButtonBox(id);bool enabled=EnabledButton(id),hot=enabled&&hover==id;
        bool main=id==Submit||id==Bid3||id==Confirm;
        if(pressed==id)r.Y+=2;
        Color fill=main?(hot?A.C(0xffe8ae):Gold):hot?A.C(0x376865):A.C(0x123e44);
        A.Box(g,r,id<=New?12:16,enabled?fill:A.C(0x154843),!enabled?A.C(0x548078):main?Gold:A.C(0x7fb4a9));
        A.Label(g,caption??labels[id],r.X+r.Width/2,r.Y+r.Height/2,id<=New||id==SkipDeal?16:19,!enabled?A.C(0x82aba3):main?Ink:Paper,true);
    }
    void CounterSwitch(Graphics g){
        var r=ButtonBox(Counter);
        if(pressed==Counter)r.Y+=2;
        A.Box(g,r,12,hover==Counter?A.C(0x376865):A.C(0x123e44),showCounter?Gold:Sea);
        A.Label(g,"记牌器",r.X+35,r.Y+20,16,showCounter?Gold:Paper,true);
        A.Box(g,new Rectangle(r.X+66,r.Y+12,30,16),8,showCounter?Gold:A.C(0x749295),None);
        Oval(g,Ink,r.X+(showCounter?82:68),r.Y+14,12,12);
    }
    void DrawCounter(Graphics g){
        int[] remaining=game.RemainingRanks();
        A.Box(g,new Rectangle(303,77,494,89),13,A.C(0x082d33,243),A.C(0x639e91));
        string caption=game.Bidding?"其他两家和底牌":"其他两家余牌";
        A.Label(g,caption+"   ·   "+remaining.Sum()+" 张",550,92,15,Sea,true);
        Fill(g,A.C(0x84bfb0,90),314,105,472,1);
        int left=309;
        for(int rank=14;rank>=0;rank--){
            bool joker=rank>=13;
            int width=joker?39:31,x=left+width/2,n=remaining[rank];
            Color dim=A.C(0x789394);
            Color ink=n==0?dim:rank==14?A.C(0xff9281):Paper;
            string face=Landlord.Faces[rank]+(joker?"王":"");
            if(rank==game.WildRank){
                A.Box(g,new Rectangle(x-14,108,28,53),7,A.C(0x794899),Lilac);
                ink=Paper;
            }
            A.Label(g,face,x,120,joker?15:18,ink,true,joker?"Microsoft YaHei UI":"Arial");
            if(n==4)A.Box(g,new Rectangle(x-12,134,24,26),6,A.C(0xffcc55,33),None);
            A.Label(g,n.ToString(),x,147,21,n==0?dim:n==4?Gold:Sea,true,"Arial");
            left+=width;
            if(rank>0)Fill(g,A.C(0x84bfb0,48),left,112,1,45);
        }
    }
    void Header(Graphics g){
        DrawButton(g,Back);DrawButton(g,Help);DrawButton(g,New);
        CounterSwitch(g);
        var level=ButtonBox(Levels);
        if(pressed==Levels)level.Y+=2;
        A.Box(g,level,12,hover==Levels?A.C(0x376865):A.C(0x123e44),Gold);
        A.Label(g,"难度  "+levelNames[(int)game.Level],level.X+59,level.Y+20,16,Gold,true);
        Poly(g,Gold,level.X+112,level.Y+17,level.X+124,level.Y+17,level.X+118,level.Y+24);
        var mode=ButtonBox(Mode);
        if(pressed==Mode)mode.Y+=2;
        A.Box(g,mode,12,game.WildMode?Violet:hover==Mode?A.C(0x376865):A.C(0x123e44),game.WildMode?Lilac:Sea);
        A.Label(g,game.WildMode?"癞子  "+Landlord.Faces[game.WildRank]:"经典模式",mode.X+45,mode.Y+20,16,Paper,true);
        Poly(g,game.WildMode?Lilac:Sea,mode.X+86,mode.Y+17,mode.X+98,mode.Y+17,mode.X+92,mode.Y+24);
        A.Label(g,"积分  "+score.ToString("+0;-0;0"),831,35,16,Gold,true);
        if(showCounter){
            var state=g.Save();
            g.TranslateTransform(486,8);g.ScaleTransform(.72f,.72f);
            for(int i=0;i<3;i++)DrawFace(g,game.Bidding?-1:game.Kitty[i],i*62,0,54,74);
            g.Restore(state);
            A.Label(g,game.Bidding?"叫分":"底分",450,21,14,Sea,true);
            A.Label(g,game.Price.ToString(),450,46,21,Gold,true,"Arial");
            A.Label(g,"倍数",644,21,14,Sea,true);
            A.Label(g,"×"+game.Multiplier,644,46,game.Multiplier>=100?14:20,Gold,true,"Arial");
            if(!dealing)DrawCounter(g);
            return;
        }
        A.Label(g,"单机斗地主",550,35,25,Paper,true);
        A.Suit(g,3,456,35,14,Gold);A.Suit(g,3,644,35,14,Gold);
        for(int i=0;i<3;i++)DrawFace(g,game.Bidding?-1:game.Kitty[i],461+i*62,87,54,74);
        A.Label(g,game.Bidding?"当前叫分":"底分",391,108,16,Sea);
        A.Label(g,game.Price.ToString(),391,139,26,Gold,true,"Arial");
        A.Label(g,"倍数",709,108,16,Sea);A.Label(g,"×"+game.Multiplier,709,139,26,Gold,true,"Arial");
    }
    void DrawPlay(Graphics g,int seat){
        int x=seat==0?550:seat==1?765:335;
        var move=game.TableMoves[seat];
        if(move==null){
            if(game.Status[seat]=="不出"){
                int y=seat==0?333:231;
                A.Box(g,new Rectangle(x-51,y-19,102,38),19,A.C(0x092e35,155),A.C(0xb4e4d6,85));
                A.Label(g,"不出",x,y,18,Sea,true);
            }
            return;
        }
        bool high=seat==game.Leader;
        int count=move.Cards.Length;
        bool split=seat!=0&&count>11;
        int rowLength=split?(count+1)/2:count;
        int yTop=seat==0?300:split?176:204;
        int width=54,height=split?64:72;
        int step=Math.Min(58,(seat==0?590:260)/Math.Max(1,rowLength-1));
        string label=names[seat]+" · "+move.Name;
        if(split)A.Label(g,move.Name,seat==1?985:115,390,17,high?Gold:Sea,true);
        else A.Label(g,label,x,yTop-20,17,high?Gold:Sea,true);
        var order=Enumerable.Range(0,count);
        if(move.AsRanks!=null)order=order.OrderByDescending(k=>move.AsRanks[k]);
        int i=0;
        foreach(int index in order){
            int row=i/rowLength,col=i%rowLength;
            int length=Math.Min(rowLength,count-row*rowLength);
            int left=x-(width+step*(length-1))/2+col*step,top=yTop+row*49;
            DrawFace(g,move.Cards[index],left,top,width,height,overlapped:step<width&&col<length-1,
                represented:move.AsRanks==null?-1:move.AsRanks[index]);
            if(high)A.Box(g,new Rectangle(left,top,width,height),7,A.C(0xffcc46,29),Gold,2);
            i++;
        }
    }
    string SelectionText(){
        var m=interpretations[interpretation];
        string index=interpretations.Count>1?(interpretation+1)+" / "+interpretations.Count+"    ·    ":"";
        string face=m.High>=13?Landlord.Faces[m.High]+"王":Landlord.Faces[m.High];
        string caption=m.Name+(m.Type==Landlord.Kind.Rocket?"":"  "+face);
        var changes=m.AsRanks.Where((r,i)=>Landlord.Rank(m.Cards[i])!=r).Select(r=>Landlord.Faces[r]).ToArray();
        return index+caption+(changes.Length==0?"":"    ·    癞子 "+Landlord.Faces[game.WildRank]+" → "+String.Join("、",changes));
    }
    void Center(Graphics g){
        if(game.Leader<0){
            Crown(g,550,213,1.04f,Gold);
            string title=game.Bidding?"叫地主":game.Turn==0?"请先出牌":names[game.Turn]+" 先出牌";
            A.Label(g,title,550,270,39,Paper,true);
            using(var p=new Pen(A.C(0xffdf94,110),1)){
                g.DrawLine(p,324,270,400,270);g.DrawLine(p,700,270,776,270);
            }
            A.Suit(g,3,406,270,12,Gold);A.Suit(g,3,694,270,12,Gold);
            A.Label(g,game.WildMode?"本局癞子为 "+Landlord.Faces[game.WildRank]+"，可代替 3 至 2，不能代替王":
                game.Bidding?"最高分得底牌，叫到 3 分直接当地主":"自由出牌，可出任意合法牌型",550,323,17,game.WildMode?Lilac:Sea);
        }else{
            for(int seat=0;seat<3;seat++)DrawPlay(g,seat);
        }
        string info=tip!=""?tip:game.Over?"本局结束":game.Turn!=0?"等待 "+names[game.Turn]+(game.Bidding?" 叫分…":" 出牌…"):
            game.Bidding?"轮到你叫分":(game.Last==null&&game.Leader>=0?"两家不出，请重新领出":"轮到你出牌")+
            (selected.Count>0?"    ·    已选 "+selected.Count+" 张":"");
        if(interpretations.Count>0)info=SelectionText();
        A.Label(g,info,550,game.Leader<0?386:398,19,Gold,true);
        if(game.Turn==0&&!game.Over){
            if(game.Bidding)for(int i=Bid0;i<=Bid3;i++)DrawButton(g,i);
            else for(int i=Skip;i<=Submit;i++)DrawButton(g,i);
            if(EnabledButton(Cycle))DrawButton(g,Cycle,"换牌型");
        }
    }
    static readonly string[] rules={
        "每人 17 张，轮流叫分。最高分得 3 张底牌并先出，没人叫就重发。",
        "地主独自一队，两名农民合作。任意一人出完，所在队伍获胜。",
        "点数从小到大为 3 至 A、2、小王、大王。跟牌须同牌型、同张数。",
        "顺子至少 5 张，连对至少 3 对，飞机至少 2 组三张，均不能含 2 和王。",
        "每组三张可带一张或一对，四张可带两张或两对。炸弹压普通牌。",
        "双王组成的火箭最大。连续两家不出，由上次出牌者重新领出。",
        "炸弹、火箭、春天和反春各翻倍。地主输赢为每名农民的两倍。"
    };
    static readonly string[] wildRules={
        "每局随机选 3 至 2 中的一个点数。四种花色都是癞子，紫色标记。",
        "癞子可以补成 3 至 2 中的任意点数，不能变成大王或小王。",
        "单出或只出两张、三张癞子时按原点数算。四张癞子为纯癞子炸弹。",
        "例如 7 是癞子，选 8 8 8 7 可以出三带一，也能出四张 8 的软炸弹。",
        "有多种出法时，点「换牌型」或按 Tab 切换。出牌后紫色牌显示变点。",
        "火箭 ＞ 纯癞子炸弹 ＞ 硬炸弹 ＞ 软炸弹。同档炸弹比较点数。",
        "每次炸弹或火箭翻倍。记牌器按实际打出的原牌扣减。"
    };
    void DrawModeOptions(Graphics g){
        A.Label(g,"选择玩法",550,165,27,Gold,true);
        for(int id=Classic;id<=Wild;id++){
            var box=ButtonBox(id);
            bool wild=id==Wild,chosen=wild==pendingWild;
            Color accent=wild?Lilac:Gold;
            A.Box(g,box,17,chosen?(wild?A.C(0x483e68):A.C(0x355644)):hover==id?A.C(0x24595c):A.C(0x123e44),
                chosen?accent:A.C(0x548078),chosen?2:1);
            int x=box.X+box.Width/2;
            Oval(g,chosen?accent:Sea,box.X+21,box.Y+21,18,18);
            Oval(g,Ink,box.X+23,box.Y+23,14,14);
            if(chosen)Oval(g,accent,box.X+26,box.Y+26,8,8);
            A.Label(g,wild?"癞子斗地主":"经典斗地主",x,box.Y+36,22,accent,true);
            A.Label(g,wild?"每局一个点数，可变牌":"标准牌型，按原点数出牌",x,box.Y+82,16,Paper);
        }
        A.Label(g,pendingWild?"癞子能补顺子、飞机和炸弹，不能变成大小王。":"标准三人对局，双王火箭最大。",550,370,18,Paper);
        A.Label(g,pendingWild?"火箭 ＞ 纯癞子炸弹 ＞ 硬炸弹 ＞ 软炸弹":"点击两种玩法或按 1 / 2 选择",550,402,17,pendingWild?Lilac:Sea,true);
        A.Label(g,pendingWild==game.WildMode?"已是当前玩法，返回后继续本局。":"切换后重新发牌，当前局不计分，保留累计积分。",550,453,16,Gold);
        DrawButton(g,Cancel,"取消");DrawButton(g,Confirm,pendingWild==game.WildMode?"返回牌桌":"切换并开局");
    }
    static string CardsText(int[] cards){
        return String.Join(" ",cards.Select(c=>c==52?"小王":c==53?"大王":Landlord.Faces[Landlord.Rank(c)]));
    }
    void Overlay(Graphics g){
        Fill(g,A.C(0x031c27,182),0,0,W,H);
        A.Box(g,new Rectangle(220,118,660,454),26,A.C(0x10383e),Gold,2);
        if(popup==Popup.Mode)DrawModeOptions(g);
        else if(popup==Popup.Levels){
            A.Label(g,"电脑难度",550,165,27,Gold,true);
            for(int i=0;i<3;i++){
                int id=Easy+i;var r=ButtonBox(id);bool current=i==(int)game.Level;
                if(pressed==id)r.Y+=2;
                A.Box(g,r,14,current?A.C(0x315546):hover==id?A.C(0x24595c):A.C(0x123e44),current?Gold:Sea);
                int cy=r.Y+r.Height/2;
                Oval(g,current?Gold:Sea,r.X+22,cy-10,20,20);
                Oval(g,Ink,r.X+24,cy-8,16,16);
                if(current)Oval(g,Gold,r.X+27,cy-5,10,10);
                A.Label(g,levelNames[i],r.X+90,cy,21,current?Gold:Paper,true);
                A.Label(g,levelHelp[i],r.X+342,cy,17,Paper);
            }
            A.Label(g,"点击或按 1 / 2 / 3 选择，下次电脑行动时生效。当前牌局保留。",550,462,16,Sea);
            DrawButton(g,Confirm,"返回牌桌");
        }else if(popup==Popup.Help){
            A.Label(g,game.WildMode?"癞子玩法":"经典玩法",550,168,26,Gold,true);
            var lines=game.WildMode?wildRules:rules;
            for(int i=0;i<lines.Length;i++)A.Label(g,lines[i],550,220+i*32,16,Paper);
            A.Label(g,"F3 切换玩法    /    右键取消    /    H 提示    /    Enter 出牌    /    空格跳过",550,456,16,Sea);
            DrawButton(g,Confirm,"知道了");
        }else if(popup==Popup.Restart){
            Crown(g,550,211,1.55f,Gold);
            A.Label(g,"重新发牌？",550,286,30,Paper,true);
            A.Label(g,"当前牌局将结束，本局不计分。",550,353,19,Sea);
            DrawButton(g,Cancel,"继续本局");DrawButton(g,Confirm,"新一局");
        }else{
            bool win=game.Won(0);
            A.Label(g,(win?"你赢了":"你输了")+"    "+game.Points(0).ToString("+0;-0;0")+" 分",550,174,32,Gold,true);
            A.Label(g,Role(game.Winner)+"获胜    ·    底分 "+game.Price+"    ×    "+game.Multiplier+" 倍   "+game.Spring,550,224,18,Sea);
            for(int j=0;j<3;j++){
                int y=276+j*74;
                A.Label(g,names[j]+"   "+Role(j)+"    "+game.Points(j).ToString("+0;-0;0"),550,y,18,game.Won(j)?Gold:Paper,true);
                string played=game.Last.AsRanks==null?CardsText(game.Last.Cards):game.Last.Name+"   "+
                    String.Join(" ",game.Last.AsRanks.OrderByDescending(r=>r).Select(r=>Landlord.Faces[r]+(r>=13?"王":"")));
                A.Label(g,j==game.Winner?"最后一手   "+played:"余牌   "+CardsText(game.Hands[j].ToArray()),550,y+28,16,Sea);
            }
            DrawButton(g,Cancel,"返回文件夹");DrawButton(g,Confirm,"再来一局");
        }
    }
    protected override void Render(Graphics g){
        g.Clear(Ink);var save=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform(Offset.X,Offset.Y);g.ScaleTransform(Fit,Fit);
        TableSurface(g);Header(g);DrawSeat(g,2,115);DrawSeat(g,1,985);
        if(dealing)DrawDeal(g);else Center(g);
        for(int i=0;!dealing&&i<game.Hands[0].Count;i++){
            int c=game.Hands[0][i];var r=CardBox(i);
            DrawFace(g,c,r.X,r.Y,r.Width,r.Height,selected.Contains(c),i==hotCard,i<game.Hands[0].Count-1);
        }
        A.Label(g,"第 "+round+" 局   ·   我   ·   "+(dealing?"收牌中":game.Bidding?(String.IsNullOrEmpty(game.Status[0])?"待叫分":game.Status[0]):Role(0))+"   ·   "+Received(0)+" 张",550,677,17,Gold,true);
        if(!dealing){
            A.Label(g,game.Bidding?"数字键 0 – 3 叫分":interpretations.Count>1?"Tab 换牌型   /   右键取消":"拖动连选   /   右键取消",160,677,15,Sea);
            A.Label(g,game.Bidding?"空格 不叫":"H 提示   /   Enter 出牌   /   空格 不出",925,677,15,Sea);
        }
        if(popup!=Popup.None)Overlay(g);
        else DrawEffects(g);
        g.Restore(save);
    }
}

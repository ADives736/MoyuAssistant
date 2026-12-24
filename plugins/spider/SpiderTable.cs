using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using A=SpiderArt;

sealed partial class SpiderWindow {
    Bitmap Face(int card){
        Bitmap image;
        if(!cards.TryGetValue(card,out image)){
            image=A.Card(card,Math.Max(130,(int)Math.Round(CW*ScaleFit*2)));
            cards.Add(card,image);
        }
        return image;
    }
    void DrawCard(Graphics g,int c,int x,int y,bool mark){
        A.Box(g,new Rectangle(x+1,y+4,CW,CH),8,A.C(0x00190e,64),Color.Transparent);
        g.DrawImage(Face(c),new Rectangle(x,y,CW,CH));
        if(mark)A.Box(g,new Rectangle(x,y,CW,CH),8,A.C(0xffcc42,37),A.Gold,3);
    }
    void Tableau(Graphics g){
        var board=dealLayout??game.State;
        for(int i=0;i<10;i++){
            int x=X(i);var pile=board.Piles[i];
            bool target=game.CanPlace(selected,row,i),over=target&&(hintTo==i||dragging&&Column(mouse)==i);
            var place=new Rectangle(x,TopY,CW,CH);
            A.Box(g,place,9,A.C(0x053f33,100),A.C(0xffffff,62));
            A.Suit(g,0,x+CW/2,TopY+66,31,A.C(0xffffff,45));
            int n=Dealing?(opening?0:pile.Count-1):dragging&&selected==i?row:pile.Count;
            for(int j=0;j<n;j++){
                int y=Y(i,j);bool face=j>=board.Down[i];
                DrawCard(g,face?pile[j]:-1,x,y,i==selected&&j>=row);
                if(face&&j+1<pile.Count&&Y(i,j+1)-y<26){
                    int h=Y(i,j+1)-y;
                    using(var fill=new SolidBrush(A.Cream))g.FillRectangle(fill,x+5,y+2,55,h);
                    A.SmallIndex(g,pile[j],x+7,y+2,h);
                }
            }
            if(target){
                int y=Y(i,Math.Max(0,n-1));
                A.Box(g,new Rectangle(x-2,y-2,CW+4,CH+4),10,over?A.C(0x00dd89,66):Color.Transparent,
                    over?A.C(0x79ffac):A.C(0x8ce7cd),over?4:2);
            }
            A.Label(g,(i+1).ToString(),x+47,94,12,i==selected||over?A.Gold:A.Mint,true,"Segoe UI");
        }
    }
    void Header(Graphics g){
        using(var b=new SolidBrush(A.C(0x052e2b,204)))g.FillRectangle(b,0,0,WidthUnits,74);
        Button(g,Back);
        A.SpiderMark(g,178,37,.8f,A.Gold);
        A.Label(g,"蜘蛛纸牌",267,36,24,A.Cream,true);
        A.Box(g,new Rectangle(337,22,80,29),14,A.C(0x246151),Color.Transparent);
        A.Label(g,messages[Array.IndexOf(levels,game.Suits)],377,36,14,A.Mint,true);
        A.Box(g,new Rectangle(426,22,80,29),14,A.C(0x246151),Color.Transparent);
        A.Label(g,game.Original?"原版":"简单版",466,36,14,A.Mint,true);
        if(game.Verified){
            A.Box(g,new Rectangle(515,22,110,29),14,A.C(0x246151),Color.Transparent);
            A.Label(g,"初始牌局有解",570,36,14,A.Gold,true);
        }
        long seconds=Elapsed;
        string time=String.Format("{0:00}:{1:00}",seconds/60,seconds%60);
        string[] statNames={"得分","步数","用时"};
        string[] values={game.Score.ToString(),game.State.Moves.ToString(),time};
        for(int k=0;k<3;k++){
            int x=691+k*146;
            A.Label(g,statNames[k],x,37,14,A.Mint);
            A.Label(g,values[k],x+64,36,22,k==0?A.Gold:A.Cream,true,"Segoe UI");
        }
    }
    void Button(Graphics g,int i){
        var r=buttons[i];
        bool dim=i==Undo&&!game.CanUndo;
        A.Box(g,r,12,i==New?hot==i?A.C(0xffecb8):A.Gold:hot==i&&!dim?A.C(0x246756):A.C(0x124d42),
            i==New?A.Gold:A.C(0xffffff,42));
        A.Label(g,labels[i],r.X+r.Width/2,r.Y+r.Height/2,16,i==New?A.Deep:dim?A.C(0x78a497):A.Cream,true);
    }
    void Foot(Graphics g){
        var board=dealLayout??game.State;
        using(var b=new SolidBrush(A.C(0x062f29,214)))g.FillRectangle(b,0,608,WidthUnits,132);
        A.Label(g,saveError?"暂时无法保存进度，本次可继续游戏。":Dealing?"发牌中  ·  点击牌桌或按 Esc 跳过":tip,560,584,15,
            saveError||hintTo>=0||hintDeal?A.Gold:A.Cream);
        A.Label(g,"收集进度    "+board.Done.Count+" / 8",93,636,15,A.Mint,true);
        for(int i=0;i<8;i++){
            int x=29+43*i;
            bool full=i<board.Done.Count;
            A.Box(g,new Rectangle(x,658,36,51),5,full?A.Cream:A.C(0x062a23),A.C(0xc9fbdd,55));
            if(full){
                int suit=board.Done[i];A.Suit(g,suit,x+18,683,23,suit%2==1?A.C(0xc23142):A.Deep);
            }else A.Label(g,(i+1).ToString(),x+18,683,14,A.C(0x81b7a5),false,"Segoe UI");
        }
        for(int i=1;i<=4;i++)Button(g,i);
        int decks=board.Stock.Count/10;
        if(hintDeal)A.Box(g,buttons[Deal],12,A.C(0xffda83,28),A.Gold,2);
        if(decks!=0){
            for(int i=0;i<decks;i++)
                g.DrawImage(Face(-1),new Rectangle(888+15*i,632-(hot==Deal?4:0),57,80));
        }else A.Box(g,new Rectangle(920,632,57,80),6,A.C(0x062a23),A.C(0xffffff,45));
        A.Label(g,decks==0?"已发完":"发牌",1052,656,17,hot==Deal||hintDeal?A.Gold:A.Cream,true);
        A.Label(g,"剩 "+decks+" 轮",1052,686,14,A.Mint);
    }
    void DrawDialog(Graphics g){
        using(var b=new SolidBrush(A.C(0x001d19,144)))g.FillRectangle(b,0,0,WidthUnits,HeightUnits);
        bool start=dialog==Dialog.Start;
        A.Box(g,start?new Rectangle(287,165,546,389):new Rectangle(287,195,546,348),23,A.C(0xfffcf3),A.C(0xfce7ac),2);
        A.Label(g,start?"选择新牌局":dialog==Dialog.Win?"八组集齐，恭喜通关！":"蜘蛛纸牌玩法",560,start?199:245,25,A.Deep,true);
        if(dialog==Dialog.Start){
            A.Label(g,"先选规则，再点花色开局。新牌局均已验证可通关。",560,227,15,A.C(0x44675e));
            ModeButton(g,SimpleChoice,"简单版",!nextOriginal);
            ModeButton(g,OriginalChoice,"原版",nextOriginal);
            string rule=nextOriginal?"同花色且点数逐张小 1 的明牌可整串移动。":"点数逐张小 1 的明牌可整串移动，花色不限。";
            A.Label(g,rule,560,312,15,A.Deep);
            for(int i=0;i<3;i++){
                int count=levels[i];var r=Choice(i+11);
                A.Box(g,r,13,hot==i+11?A.C(0xcdefdd):A.C(0xe7f3ec),A.C(0xb0d4c0));
                for(int j=0;j<count;j++)A.Suit(g,j,r.X+68+24*(j-(count-1)/2f),r.Y+32,23,j%2==0?A.Deep:A.C(0xd23443));
                A.Label(g,messages[i],r.X+68,r.Y+68,17,A.Deep,true);
                A.Label(g,new[]{"入门","进阶","挑战"}[i],r.X+68,r.Y+92,13,A.C(0x477369));
            }
            A.Label(g,game.CanRestart?"另开一局或重玩本局会清空当前进度。":"选择花色后将替换当前牌局。",560,530,14,A.C(0x44675e));
        }else if(dialog==Dialog.Help){
            string[] lines={"将牌接在点数大 1 的牌下，不限花色。空列可接牌。",
                game.Original?"原版整串移动要求明牌同花色，点数逐张小 1。":"简单版明牌点数逐张小 1 即可整串移动，花色不限。",
                "只有同花色的 K 到 A 才会自动收起，收齐 8 组获胜。",
                "发牌时每列各加一张。请先填满所有空列。",
                "Ctrl + Z 撤销     H 提示     空格发牌     F2 新一局"};
            for(int i=0;i<lines.Length;i++)A.Label(g,lines[i],560,297+i*32,16,A.Deep,i==4);
        }else{
            A.SpiderMark(g,560,312,1.5f,A.C(0xbb832a));
            A.Label(g,"得分 "+game.Score+"     步数 "+game.State.Moves+"     用时 "+Elapsed/60+" 分 "+Elapsed%60+" 秒",560,388,18,A.Deep,true);
        }
        if(dialog==Dialog.Win){
            DialogButton(g,14,"再来一局");
            DialogButton(g,15,"返回文件夹");
        }else{
            DialogButton(g,10,dialog==Dialog.Help?"知道了":"取消");
            if(dialog==Dialog.Start&&game.CanRestart)DialogButton(g,RestartChoice,"重玩本局",true);
        }
    }
    void ModeButton(Graphics g,int id,string label,bool active){
        var r=Choice(id);
        var fill=active?A.Deep:hot==id?A.C(0xcdefdd):A.C(0xe7f3ec);
        var color=active?A.Cream:A.Deep;
        A.Box(g,r,12,fill,active?A.Deep:A.C(0xb0d4c0));
        int center=r.Y+r.Height/2;
        A.Box(g,new Rectangle(r.X+18,center-6,12,12),6,Color.Transparent,active?A.Gold:A.C(0x628e7e));
        if(active)A.Box(g,new Rectangle(r.X+21,center-3,6,6),3,A.Gold,Color.Transparent);
        A.Label(g,label,r.X+r.Width/2,center,16,color,true);
    }
    void DialogButton(Graphics g,int id,string text,bool secondary=false){
        var r=Choice(id);
        Color fill=secondary?hot==id?A.C(0xcdefdd):A.C(0xe7f3ec):hot==id?A.C(0x118c70):A.Deep;
        A.Box(g,r,12,fill,secondary?A.C(0xb0d4c0):Color.Transparent);
        A.Label(g,text,r.X+r.Width/2,r.Y+r.Height/2,16,secondary?A.Deep:A.Cream,true);
    }
    void ConfigureTable(Graphics g){
        g.TranslateTransform(Offset.X,Offset.Y);g.ScaleTransform(ScaleFit,ScaleFit);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
    }
    void PaintTable(Graphics g){
        g.DrawImageUnscaled(felt,0,0);
        ConfigureTable(g);
        Header(g);Tableau(g);Foot(g);
    }
    protected override void Render(Graphics g){
        if(ClientSize.Width<1||ClientSize.Height<1)return;
        if(felt==null)felt=A.Felt(ClientSize);
        if(Dealing){DrawDeal(g);return;}
        PaintTable(g);
        if(dragging&&selected>=0){
            var p=game.State.Piles[selected];
            for(int i=row;i<p.Count;i++)DrawCard(g,p[i],mouse.X-grab.X,mouse.Y-grab.Y+Y(selected,i)-Y(selected,row),true);
        }
        if(dialog!=Dialog.None)DrawDialog(g);
    }
}

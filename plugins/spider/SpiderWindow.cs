using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using A=SpiderArt;

sealed partial class SpiderWindow : GameWindow, IMiniGame {
    const int WidthUnits=1120,HeightUnits=740,TopY=111,Gap=108,CW=94,CH=132,BottomY=563;
    const int Back=0,Undo=1,Hint=2,Rules=3,New=4,Deal=5;
    const int RestartChoice=16,SimpleChoice=17,OriginalChoice=18;
    static readonly Rectangle[] buttons={
        new Rectangle(20,16,114,42),new Rectangle(407,648,92,44),new Rectangle(510,648,92,44),
        new Rectangle(613,648,92,44),new Rectangle(716,648,118,44),new Rectangle(882,620,215,100)
    };
    static readonly string[] labels={"‹  迷你游戏","撤销","提示","玩法","新一局"};
    static readonly string[] messages={"单花色","双花色","四花色"};
    static readonly int[] levels={1,2,4};
    const string DefaultTip="拖动纸牌，或先点选再点目标列。双击可自动接牌。";
    readonly Random random;
    readonly Action leave;
    readonly bool testing;
    readonly string path;
    readonly Timer timer=new Timer{Interval=500};
    readonly Stopwatch watch=new Stopwatch();
    readonly Dictionary<int,Bitmap> cards=new Dictionary<int,Bitmap>();
    Bitmap felt;
    Spider game;
    enum Dialog {None,Start,Help,Win}
    Dialog dialog;
    int selected=-1,row=-1,hintTo=-1,hintIndex,hot=-1,push=-1;
    bool dragging,held,saveError,hintDeal,nextOriginal;
    Point mouse,origin,grab;
    string tip=DefaultTip;
    long shownTime;
    public SpiderWindow(Action back,bool test){
        testing=test;leave=back;random=test?new Random(27):new Random();
        Text="蜘蛛纸牌    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
        KeyPreview=true;DoubleBuffered=true;ImeMode=ImeMode.Disable;
        var screen=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((screen.Width-48f)/WidthUnits,(screen.Height-Ui.Px(80))/(float)HeightUnits));
        ClientSize=new Size((int)(WidthUnits*scale),(int)(HeightUnits*scale));
        MinimumSize=new Size(Math.Min(790,Width),Math.Min(540,Height));
        if(test){ShowInTaskbar=false;Opacity=0;}
        path=Path.Combine(test?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader"),"spider.dat");
        try{if(!test&&File.Exists(path))game=Spider.Load(path);}
        catch(Exception){tip="上次存档无法读取，已准备一局新牌。";}
        if(game==null){game=new Spider(1,random);freshDeal=true;}
        else if(!game.Verified)tip="已恢复旧牌局，尚未验证解法。按 F2 可另开一局有解的牌。";
        if(game.Won)dialog=Dialog.Win;
        timer.Tick+=delegate{
            if(shownTime!=Elapsed){shownTime=Elapsed;Invalidate(new Rectangle(0,0,ClientSize.Width,ClientSize.Height/9));}
        };
        Activated+=delegate{Resume();};
        // Hidden test windows can lose focus to unrelated apps during playback.
        // Their tests exercise interruption explicitly through Conceal().
        if(!test)Deactivate+=delegate{EndDeal(false);Stop();CancelDrag();Save();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
        Resize+=delegate{CancelDrag();ClearArt();if(WindowState==FormWindowState.Minimized){EndDeal(false);Stop();}Invalidate();};
    }
    long Elapsed {get{return game.Seconds+watch.ElapsedMilliseconds/1000;}}
    void Resume(){
        if(!testing&&!Dealing&&Visible&&WindowState!=FormWindowState.Minimized&&dialog==Dialog.None&&!game.Won){
            watch.Start();timer.Start();
        }
    }
    void Stop(){timer.Stop();watch.Stop();}
    void Save(){
        long stored=game.Seconds;
        try{game.Seconds=Elapsed;game.Save(path);saveError=false;}
        catch(Exception){saveError=true;}
        finally{game.Seconds=stored;}
    }
    public void Reveal(){
        if(freshDeal){freshDeal=false;BeginDeal(null);}
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();Resume();Invalidate();
    }
    public void Conceal(){EndDeal(false);Stop();CancelDrag();Save();Hide();}
    void ClearArt(){
        ResetDealLayer();
        if(felt!=null){felt.Dispose();felt=null;}
        foreach(var image in cards.Values)image.Dispose();cards.Clear();
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){Stop();Save();dealTimer.Dispose();timer.Dispose();ClearArt();}
        base.Dispose(disposing);
    }
    void ResetSelection(){selected=row=hintTo=-1;hintDeal=false;CancelDrag();}
    void CancelDrag(){held=dragging=false;push=-1;Capture=false;Invalidate();}
    void SetDialog(Dialog mode){
        if(hintTo>=0||hintDeal)tip=DefaultTip;
        ResetSelection();hintIndex=0;hot=-1;dialog=mode;
        if(mode==Dialog.Start)nextOriginal=game.Original;
        if(mode==Dialog.None)Resume();else Stop();
        Invalidate();
    }
    void Start(int suits,bool original=false){
        game=new Spider(suits,random,original);
        BeginOpening();
    }
    void BeginOpening(){
        watch.Reset();tip=DefaultTip;
        BeginDeal(null);SetDialog(Dialog.None);Save();
    }
    void Changed(int before){
        ResetSelection();hintIndex=0;
        tip=game.State.Done.Count>before?"收齐一组同花色，奖励 100 分。":DefaultTip;
        if(game.Won){if(!Dealing)SetDialog(Dialog.Win);}
        else if(game.Options().Count==0)tip=NoMoveTip();
        Save();Invalidate();
    }
    void TryMove(int to){
        int before=game.State.Done.Count;
        if(game.Move(selected,row,to))Changed(before);
        else{tip="可移到空列，或接在点数大 1 的牌下，接牌花色不限。";Invalidate();}
    }
    string NoMoveTip(){
        return game.State.Stock.Count>0&&!game.Empty?"暂无接牌建议，可点右下角发牌。":"暂无接牌建议，可尝试撤销或重开。";
    }
    void ShowHint(){
        ResetSelection();
        var moves=game.Options();
        var route=game.SolutionHint();
        if(route!=null){
            moves.RemoveAll(move=>move.From==route.From&&move.Row==route.Row&&move.To==route.To);
            moves.Insert(0,route);
        }
        if(moves.Count==0){
            tip=NoMoveTip();
        }else{
            hintIndex%=moves.Count;
            var best=moves[hintIndex++];
            tip=best==route?"已验证路线 · ":"可选走法 · ";
            if(best.From<0){
                hintDeal=true;
                tip+="点右下角发牌。";
            }else{
                selected=best.From;row=best.Row;hintTo=best.To;
                tip+=String.Format("从第 {0} 列移到第 {1} 列。",selected+1,hintTo+1);
            }
            if(moves.Count>1)tip+=" 再按 H 换一条提示。";
        }
        if(route==null&&game.Verified){
            int back=game.UndosToRoute();
            tip+=back>0?" 撤销 "+back+" 步可回到已验证路线。":" 按 F2 可重玩本局。";
        }
        Invalidate();
    }
    void Act(int key){
        if(Dealing){
            if(key==Deal)return;
            EndDeal(true);
        }
        if(dialog!=Dialog.None){
            if(dialog==Dialog.Start&&key>=11&&key<=13)Start(levels[key-11],nextOriginal);
            else if(dialog==Dialog.Start&&key==RestartChoice){if(game.Restart())BeginOpening();}
            else if(dialog==Dialog.Start&&(key==SimpleChoice||key==OriginalChoice)){
                nextOriginal=key==OriginalChoice;Invalidate();
            }
            else if(key==10)SetDialog(game.Won?Dialog.Win:Dialog.None);
            else if(dialog==Dialog.Win&&key==14)SetDialog(Dialog.Start);
            else if(dialog==Dialog.Win&&key==15)leave();
            return;
        }
        int before=game.State.Done.Count;
        switch(key){
            case Back:leave();return;
            case Undo:if(game.Undo()){Changed(before);tip="已撤销上一步。";}else tip="暂无可撤销的操作。";break;
            case Hint:ShowHint();break;
            case New:SetDialog(Dialog.Start);break;
            case Rules:SetDialog(Dialog.Help);break;
            case Deal:
                var previous=game.State.Copy();
                if(game.Deal()){BeginDeal(previous);Changed(before);}
                else tip=game.State.Stock.Count==0?"余牌已发完。":"请先填满所有空列，再发牌。";
                break;
        }
        Invalidate();
    }
    Rectangle Choice(int id){
        if(id==10)return dialog==Dialog.Start&&game.CanRestart?new Rectangle(392,466,160,43):new Rectangle(468,466,184,43);
        if(id==RestartChoice)return new Rectangle(568,466,160,43);
        if(id==SimpleChoice||id==OriginalChoice)return new Rectangle(id==SimpleChoice?344:565,245,211,45);
        if(id==14||id==15)return new Rectangle(id==14?362:575,443,183,46);
        return new Rectangle(344+(id-11)*148,333,136,112);
    }
    int ButtonAt(Point p){
        if(dialog==Dialog.Win)return Choice(14).Contains(p)?14:Choice(15).Contains(p)?15:-1;
        if(dialog!=Dialog.None){
            if(Choice(10).Contains(p))return 10;
            if(dialog==Dialog.Start){
                if(game.CanRestart&&Choice(RestartChoice).Contains(p))return RestartChoice;
                if(Choice(SimpleChoice).Contains(p))return SimpleChoice;
                if(Choice(OriginalChoice).Contains(p))return OriginalChoice;
                for(int i=11;i<=13;i++)if(Choice(i).Contains(p))return i;
            }
            return -1;
        }
        for(int i=0;i<buttons.Length;i++)if(buttons[i].Contains(p))return i;
        return -1;
    }
    static int X(int col){return 27+col*Gap;}
    int Y(int col,int i){
        var board=dealLayout??game.State;
        int down=board.Down[col],up=Math.Max(0,board.Piles[col].Count-1-down);
        double space=BottomY-TopY-CH;
        double gap=Math.Min(29,(space-down*13)/Math.Max(1,up));
        return TopY+13*Math.Min(i,down)+(int)Math.Round(Math.Max(0,i-down)*gap);
    }
    int Column(Point p){
        if(p.Y<TopY-14||p.Y>BottomY+20||p.X<20||p.X>=1100)return -1;
        return (p.X-20)/Gap;
    }
    int Pick(int c,Point p){
        if(c<0||p.X<X(c)||p.X>=X(c)+CW)return -1;
        for(int i=game.State.Piles[c].Count-1;i>=game.State.Down[c];i--){
            int y=Y(c,i);
            if(p.Y>=y&&p.Y<y+CH)return i;
        }
        return -1;
    }
    float ScaleFit {get{return Math.Max(.01f,Math.Min(ClientSize.Width/(float)WidthUnits,ClientSize.Height/(float)HeightUnits));}}
    PointF Offset {get{return new PointF((ClientSize.Width-WidthUnits*ScaleFit)/2,(ClientSize.Height-HeightUnits*ScaleFit)/2);}}
    Point Logical(Point p){return new Point((int)((p.X-Offset.X)/ScaleFit),(int)((p.Y-Offset.Y)/ScaleFit));}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);var p=Logical(e.Location);
        if(Dealing){
            int button=ButtonAt(p);
            if(button==Deal)return;
            EndDeal(true);
            if(button<0||game.Won)return;
        }
        if(e.Button!=MouseButtons.Left){ResetSelection();hintIndex=0;tip=DefaultTip;return;}
        push=ButtonAt(p);if(push!=-1||dialog!=Dialog.None)return;
        hintIndex=0;hintDeal=false;
        int col=Column(p),i=Pick(col,p);
        if(selected>=0&&col!=selected&&game.CanPlace(selected,row,col)){TryMove(col);return;}
        if(!game.CanPick(col,i)){
            ResetSelection();
            tip=i<0?DefaultTip:game.Original?"整串移动时，明牌须同花色且点数逐张小 1。":"整串移动时，明牌点数须逐张小 1，花色不限。";
            return;
        }
        selected=col;row=i;hintTo=-1;tip="点击高亮目标列，或直接把选中的牌拖过去。";
        if(e.Clicks==2){
            var choices=game.Options(col,i);
            if(choices.Count>0)TryMove(choices[0].To);else tip="选中的牌暂时无处可接。";
            Invalidate();return;
        }
        held=true;Capture=true;origin=mouse=p;grab=new Point(p.X-X(col),p.Y-Y(col,i));Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);mouse=Logical(e.Location);
        if(Dealing)return;
        if(held){
            dragging=dragging||Math.Abs(mouse.X-origin.X)+Math.Abs(mouse.Y-origin.Y)>5;
            if(dragging){Invalidate();return;}
        }
        int id=ButtonAt(mouse);
        if(hot!=id){hot=id;Invalidate();}
        int col=Column(mouse);
        Cursor=id>=0||dialog==Dialog.None&&(game.CanPick(col,Pick(col,mouse))||game.CanPlace(selected,row,col))?Cursors.Hand:Cursors.Default;
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=-1;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);var p=Logical(e.Location);
        int id=push;bool moved=dragging;
        CancelDrag();
        if(e.Button!=MouseButtons.Left)return;
        if(id>=0&&ButtonAt(p)==id){Act(id);return;}
        if(moved){
            int target=Column(p);
            if(target<0||target==selected){ResetSelection();tip=DefaultTip;}else TryMove(target);
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Space&&(msg.LParam.ToInt64()&0x40000000L)!=0)return true;
        if(Dealing&&key==Keys.Escape){EndDeal(true);return true;}
        if(key==Keys.Escape){
            if(dialog==Dialog.Win)leave();
            else if(dialog!=Dialog.None)Act(10);
            else if(selected>=0||hintDeal){ResetSelection();hintIndex=0;tip=DefaultTip;}
            else leave();
            return true;
        }
        if(dialog==Dialog.None){
            if(key==(Keys.Control|Keys.Z)){Act(Undo);return true;}
            if(key==Keys.H){Act(Hint);return true;}
            if(key==Keys.Space){Act(Deal);return true;}
            if(key==Keys.F2){Act(New);return true;}
            if(key==Keys.F1){Act(Rules);return true;}
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}


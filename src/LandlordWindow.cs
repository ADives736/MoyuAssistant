using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

sealed partial class LandlordWindow : GameWindow, IMiniGame {
    const int W=1100,H=700;
    const int Back=0,Help=1,New=2,Skip=3,Hint=4,Submit=5,Bid0=6,Bid3=9,Cancel=10,Confirm=11;
    const int Levels=12,Easy=13,Normal=14,Hard=15,Counter=16,SkipDeal=17;
    const int Mode=18,Cycle=19,Classic=20,Wild=21;
    static readonly string[] levelNames={"简单","普通","困难"};
    static readonly string[] levelHelp={"按当前牌型和点数出牌，保留原来的打法","规划剩牌，尽量用更少的手数出完","记住已出的牌，推演残局，配合队友收尾"};
    static readonly Rectangle[] buttons={
        new Rectangle(22,15,127,40),new Rectangle(884,15,80,40),new Rectangle(975,15,103,40),
        new Rectangle(350,422,116,48),new Rectangle(482,422,116,48),new Rectangle(614,422,136,48),
        new Rectangle(292,422,117,48),new Rectangle(425,422,117,48),new Rectangle(558,422,117,48),new Rectangle(691,422,117,48),
        new Rectangle(369,490,168,48),new Rectangle(563,490,168,48),
        new Rectangle(277,15,139,40),new Rectangle(267,207,566,68),
        new Rectangle(267,287,566,68),new Rectangle(267,367,566,68),
        new Rectangle(672,15,106,40),new Rectangle(840,86,170,40),
        new Rectangle(159,15,108,40),new Rectangle(762,422,114,48),
        new Rectangle(264,209,276,121),new Rectangle(560,209,276,121)
    };
    static readonly string[] labels={"‹  迷你游戏","玩法","新一局","不出","提示","出牌","不叫","1 分","2 分","3 分"};
    static readonly string[] names={"我","橘子","阿灰"};
    enum Popup {None,Help,Restart,Result,Levels,Mode}
    Popup popup;
    readonly Action leave;
    readonly Timer timer=new Timer{Interval=920};
    readonly Random rng;
    readonly bool testing;
    readonly string levelFile,counterFile,modeFile;
    bool active,showCounter,pendingWild;
    readonly List<Landlord.Move> interpretations=new List<Landlord.Move>();
    int interpretation;
    Landlord game;
    int score,round=1,hover=-1,pressed=-1,hintIndex,dragStart=-1,hotCard=-1;
    readonly HashSet<int> selected=new HashSet<int>();
    HashSet<int> initial;
    string tip="";
    Bitmap table;
    public LandlordWindow(Action back,bool test){
        leave=back;testing=test;rng=test?new Random(35):new Random();
        levelFile=Path.Combine(test?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader"),"landlord-level.txt");
        counterFile=Path.Combine(Path.GetDirectoryName(levelFile),"landlord-counter.txt");
        modeFile=Path.Combine(Path.GetDirectoryName(levelFile),"landlord-mode.txt");
        showCounter=test||ReadCounter();
        game=new Landlord(rng,test?Landlord.Difficulty.Hard:ReadLevel(),!test&&ReadWildMode());
        Text="单机斗地主    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;KeyPreview=true;ImeMode=ImeMode.Disable;
        var area=Screen.PrimaryScreen.WorkingArea;
        float s=Math.Min(Ui.Dpi,Math.Min((area.Width-48f)/W,(area.Height-Ui.Px(80))/(float)H));
        ClientSize=new Size((int)(s*W),(int)(s*H));
        MinimumSize=new Size(Math.Min(790,Width),Math.Min(535,Height));
        if(test){ShowInTaskbar=false;Opacity=0;}
        timer.Tick+=delegate{timer.Stop();if(CanThink)Computer();};
        dealTimer.Tick+=delegate{AdvanceDeal((int)dealClock.ElapsedMilliseconds);};
        effectTimer.Tick+=delegate{UpdateEffects();};
        Activated+=delegate{active=true;Schedule();};
        Deactivate+=delegate{active=false;Schedule();ClearEffects();ReleaseMouse();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)ClearEffects();ClearTable();ReleaseMouse();Schedule();Invalidate();};
        FormClosing+=(s1,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    bool ReadCounter(){
        try{return !File.Exists(counterFile)||File.ReadAllText(counterFile).Trim()!="0";}
        catch(IOException){return true;}
        catch(UnauthorizedAccessException){return true;}
    }
    bool ReadWildMode(){
        try{return File.Exists(modeFile)&&File.ReadAllText(modeFile).Trim()=="wild";}
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
    void ConfirmMode(){
        if(pendingWild==game.WildMode){ShowPopup(Popup.None);return;}
        game=new Landlord(rng,game.Level,pendingWild);
        round++;StartDeal(false);
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(modeFile));
            File.WriteAllText(modeFile,pendingWild?"wild":"classic");
        }catch(IOException){tip="玩法设置仅本次有效";}
        catch(UnauthorizedAccessException){tip="玩法设置仅本次有效";}
    }
    void ToggleCounter(){
        showCounter=!showCounter;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(counterFile));
            File.WriteAllText(counterFile,showCounter?"1":"0");
        }catch(IOException){tip="记牌器设置仅本次有效";}
        catch(UnauthorizedAccessException){tip="记牌器设置仅本次有效";}
        Invalidate();
    }
    Landlord.Difficulty ReadLevel(){
        try{
            int value;
            if(File.Exists(levelFile)&&int.TryParse(File.ReadAllText(levelFile),out value)&&value>=0&&value<=2)
                return (Landlord.Difficulty)value;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return Landlord.Difficulty.Hard;
    }
    void SelectLevel(int id){
        game.Level=(Landlord.Difficulty)(id-Easy);
        tip="电脑难度已切换为"+levelNames[id-Easy];
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(levelFile));
            File.WriteAllText(levelFile,(id-Easy).ToString());
        }catch(IOException){tip+="（仅本次有效）";}
        catch(UnauthorizedAccessException){tip+="（仅本次有效）";}
        ShowPopup(Popup.None);
    }
    bool Running {get{return Visible&&WindowState!=FormWindowState.Minimized&&active&&popup==Popup.None;}}
    bool CanThink {get{return Running&&!dealing&&!game.Over&&game.Turn!=0;}}
    void Schedule(){
        timer.Enabled=CanThink;
        dealTimer.Enabled=Running&&dealing;
        if(dealTimer.Enabled)dealClock.Start();else dealClock.Stop();
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();Schedule();Invalidate();
    }
    public void Conceal(){timer.Stop();dealTimer.Stop();dealClock.Stop();ClearEffects();ReleaseMouse();Hide();}
    void ClearTable(){if(table!=null){table.Dispose();table=null;}}
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){
            timer.Dispose();effectTimer.Dispose();dealTimer.Dispose();ClearTable();
            if(dealBack!=null){dealBack.Dispose();dealBack=null;}
        }
        base.Dispose(disposing);
    }
    void ReleaseMouse(){pressed=hover=hotCard=dragStart=-1;Capture=false;}
    void ShowPopup(Popup value){
        if(value!=Popup.None)ClearEffects();
        if(value!=Popup.None||pressed<InteractionBase)ReleaseMouse();
        popup=value;Schedule();Invalidate();
    }
    void Changed(string message=""){
        selected.Clear();interpretations.Clear();interpretation=hintIndex=0;tip=message;
        if(game.Over){score+=game.Points(0);ShowPopup(Popup.Result);}
        else ShowPopup(Popup.None);
    }
    void Computer(){
        bool bidding=game.Bidding;
        if(game.Step())AfterAction(bidding);
    }
    void AfterAction(bool bidding){
        bool redeal=bidding&&game.Bidding&&game.Status.All(String.IsNullOrEmpty);
        if(redeal)StartDeal(true);
        else Changed();
    }
    void PreviewSelection(Landlord.Move suggested=null){
        interpretations.Clear();interpretation=0;
        if(!game.WildMode||selected.Count==0)return;
        interpretations.AddRange(game.Interpretations(selected.ToArray()));
        if(suggested!=null)interpretation=Math.Max(0,interpretations.FindIndex(m=>
            m.Type==suggested.Type&&m.High==suggested.High&&m.BombPower==suggested.BombPower));
    }
    void Suggest(){
        var moves=game.Options();selected.Clear();interpretations.Clear();
        if(moves.Count==0)tip="没有能压过的牌，点「不出」继续";
        else{
            var m=moves[hintIndex++%moves.Count];selected.UnionWith(m.Cards);
            PreviewSelection(m);
            tip=m.Name+(moves.Count>1?"    ·    再点提示可换一组":"");
        }
        Invalidate();
    }
    bool EnabledButton(int id){
        if(popup==Popup.Mode)return id==Classic||id==Wild||id==Confirm||id==Cancel;
        if(popup==Popup.Levels)return id==Confirm||id>=Easy&&id<=Hard;
        if(popup!=Popup.None)return id==Confirm||id==Cancel&&popup!=Popup.Help;
        if(id==Levels||id==Counter||id==Mode)return true;
        if(id==Classic||id==Wild)return false;
        if(id==SkipDeal)return dealing;
        if(dealing)return id<=New;
        if(id>=InteractionBase)return id<InteractionBase+6&&!game.Over;
        if(id<=New)return true;
        if(game.Turn!=0||game.Over)return false;
        if(game.Bidding)return id==Bid0||id>Bid0+game.Price&&id<=Bid3;
        return id==Skip&&game.Last!=null||id==Hint||id==Submit||id==Cycle&&interpretations.Count>1;
    }
    void Act(int id){
        if(id<0||!EnabledButton(id))return;
        if(id>=Easy&&id<=Hard){SelectLevel(id);return;}
        if(id>=InteractionBase){Interact(id);return;}
        switch(id){
            case Back:leave();break;
            case New:ShowPopup(Popup.Restart);break;
            case Help:ShowPopup(Popup.Help);break;
            case Mode:pendingWild=game.WildMode;ShowPopup(Popup.Mode);break;
            case Classic:case Wild:pendingWild=id==Wild;Invalidate();break;
            case Cycle:interpretation=(interpretation+1)%interpretations.Count;tip="";Invalidate();break;
            case Levels:ShowPopup(Popup.Levels);break;
            case Counter:ToggleCounter();break;
            case SkipDeal:AdvanceDeal(DealDuration);break;
            case Cancel:if(popup==Popup.Result)leave();else ShowPopup(Popup.None);break;
            case Confirm:
                if(popup==Popup.Mode)ConfirmMode();
                else if(popup==Popup.Help||popup==Popup.Levels)ShowPopup(Popup.None);
                else{round++;game=new Landlord(rng,game.Level,game.WildMode);StartDeal(false);}
                break;
            case Hint:Suggest();break;
            case Skip:if(game.Pass())Changed();break;
            case Submit:
                var cards=selected.ToArray();
                if(interpretations.Count>0?game.PlayMove(interpretations[interpretation]):game.Play(cards))Changed();
                else{
                    bool invalid=game.WildMode?Landlord.WildMoves(cards,null,game.WildRank,true).Count==0:Landlord.Parse(cards)==null;
                    tip=cards.Length==0?"请先选牌，也可以点「提示」":invalid?
                        "所选的牌不能组成有效牌型":"请用同牌型的大牌、炸弹或火箭压过上家";
                    Invalidate();
                }
                break;
            default:if(game.Bid(id-Bid0))AfterAction(true);break;
        }
    }
    float Fit {get{return Math.Max(.01f,Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H));}}
    PointF Offset {get{return new PointF((ClientSize.Width-Fit*W)/2,(ClientSize.Height-Fit*H)/2);}}
    Point Logical(Point p){return new Point((int)((p.X-Offset.X)/Fit),(int)((p.Y-Offset.Y)/Fit));}
    Rectangle ButtonBox(int id){
        var r=buttons[id];
        if(id==Confirm&&(popup==Popup.Help||popup==Popup.Levels))r.X=(W-r.Width)/2;
        return r;
    }
    int ButtonAt(Point p){
        for(int i=0;i<buttons.Length;i++)if(EnabledButton(i)&&ButtonBox(i).Contains(p))return i;
        for(int id=InteractionBase;id<InteractionBase+6;id++)
            if(EnabledButton(id)&&InteractionBox(id).Contains(p))return id;
        return -1;
    }
    int Spacing {get{return Math.Min(56,956/Math.Max(1,game.Hands[0].Count-1));}}
    Rectangle CardBox(int i){
        int x=(W-94-Spacing*(game.Hands[0].Count-1))/2+i*Spacing;
        return new Rectangle(x,521-(selected.Contains(game.Hands[0][i])?29:0),94,132);
    }
    int CardAt(Point p){
        if(popup!=Popup.None||game.Bidding||game.Turn!=0)return -1;
        for(int i=game.Hands[0].Count-1;i>=0;i--)if(CardBox(i).Contains(p))return i;
        return -1;
    }
    void DragTo(int index){
        selected.Clear();selected.UnionWith(initial);
        bool remove=initial.Contains(game.Hands[0][dragStart]);
        for(int i=Math.Min(index,dragStart);i<=Math.Max(index,dragStart);i++){
            int c=game.Hands[0][i];
            if(remove)selected.Remove(c);else selected.Add(c);
        }
        PreviewSelection();tip="";hintIndex=0;Invalidate();
    }
    void Deselect(){ReleaseMouse();selected.Clear();interpretations.Clear();tip="";hintIndex=0;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Right){if(popup==Popup.None)Deselect();return;}
        if(e.Button!=MouseButtons.Left)return;
        Point p=Logical(e.Location);
        pressed=ButtonAt(p);dragStart=CardAt(p);
        if(dragStart>=0){initial=new HashSet<int>(selected);DragTo(dragStart);}
        Capture=true;Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);Point p=Logical(e.Location);
        if(dragStart>=0&&Capture){
            int i=Math.Max(0,Math.Min(game.Hands[0].Count-1,(p.X-CardBox(0).X)/Spacing));
            DragTo(i);return;
        }
        int b=ButtonAt(p),c=CardAt(p);
        if(hover!=b||hotCard!=c){hover=b;hotCard=c;Invalidate();}
        Cursor=b>=0||c>=0?Cursors.Hand:Cursors.Default;
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);int id=pressed;ReleaseMouse();
        if(e.Button==MouseButtons.Left&&id>=0&&ButtonAt(Logical(e.Location))==id)Act(id);
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hotCard=hover=-1;Invalidate();}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape){
            if(popup==Popup.Result)leave();
            else if(popup!=Popup.None)ShowPopup(Popup.None);
            else if(selected.Count>0)Deselect();else leave();
            return true;
        }
        if(popup!=Popup.None){
            if(popup==Popup.Mode&&(key==Keys.D1||key==Keys.NumPad1||key==Keys.Left))Act(Classic);
            else if(popup==Popup.Mode&&(key==Keys.D2||key==Keys.NumPad2||key==Keys.Right))Act(Wild);
            else if(popup==Popup.Levels&&key>=Keys.D1&&key<=Keys.D3)Act(Easy+(int)key-(int)Keys.D1);
            else if(popup==Popup.Levels&&key>=Keys.NumPad1&&key<=Keys.NumPad3)Act(Easy+(int)key-(int)Keys.NumPad1);
            else if(key==Keys.Enter)Act(Confirm);
            else return base.ProcessCmdKey(ref msg,key);
            return true;
        }
        if(key==Keys.F1)Act(Help);
        else if(key==Keys.F2)Act(New);
        else if(key==Keys.F3)Act(Mode);
        else if(key==Keys.Tab&&EnabledButton(Cycle))Act(Cycle);
        else if(key==Keys.D)Act(Levels);
        else if(key==Keys.C)Act(Counter);
        else if(key==Keys.H)Act(Hint);
        else if(key==Keys.Enter)Act(dealing?SkipDeal:Submit);
        else if(key==Keys.Space)Act(game.Bidding?Bid0:Skip);
        else if(key>=Keys.D0&&key<=Keys.D3)Act(Bid0+(int)key-(int)Keys.D0);
        else if(key>=Keys.NumPad0&&key<=Keys.NumPad3)Act(Bid0+(int)key-(int)Keys.NumPad0);
        else return base.ProcessCmdKey(ref msg,key);
        return true;
    }
}

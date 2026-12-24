using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

sealed partial class LinkWindow : GameWindow, IMiniGame {
    const int W=760,H=738,Middle=405;
    const int None=-1,Back=-2,Restart=-3,Hint=-4,Mix=-5,Pause=-6,
        Easy=-9,Accept=-10,Cancel=-11;
    readonly Action leave;
    readonly Random random;
    readonly bool testing;
    readonly Stopwatch watch=new Stopwatch(),effects=Stopwatch.StartNew();
    readonly Timer pulse=new Timer();
    LinkBoard board;
    int level,cell,selected=None,hot=None,down=None,pending=None;
    int hintA=None,hintB=None,hints,mixes;
    bool started,paused;
    Point[] route;
    long linkedAt,noticeEnd,shownSecond;
    string notice;
    bool Won {get{return board.Remaining==0;}}
    bool Dialog {get{return pending>=0||paused||Won&&route==null;}}
    float Zoom {get{return Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);}}
    int LeftEdge {get{return (W-board.Cols*cell)/2;}}
    int TopEdge {get{return Middle-board.Rows*cell/2;}}

    public LinkWindow(Action back,bool test){
        leave=back;testing=test;random=test?new Random(83):new Random();
        Text="连连看    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
        StartPosition=FormStartPosition.CenterScreen;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-Ui.Px(64))/(float)H,(area.Width-32f)/W));
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        if(test){Opacity=0;ShowInTaskbar=false;}
        NewGame(0);
        pulse.Tick+=delegate{TickGame();};
        Deactivate+=delegate{SuspendGame();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)SuspendGame();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        SyncClock();Invalidate();
    }
    public void Conceal(){SuspendGame();Hide();}
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed)pulse.Dispose();
        base.Dispose(disposing);
    }
    void SuspendGame(){
        down=hot=None;route=null;notice=null;
        if(started&&!Won)paused=true;
        SyncClock();Invalidate();
    }
    void SyncClock(){
        if(started&&!Won&&!paused&&pending<0&&Visible)watch.Start();
        else watch.Stop();
        int interval=route==null?150:20;
        if(pulse.Interval!=interval)pulse.Interval=interval;
        pulse.Enabled=Visible&&(watch.IsRunning||route!=null||notice!=null);
    }
    void TickGame(){
        bool repaint=route!=null||shownSecond!=watch.ElapsedMilliseconds/1000;
        shownSecond=watch.ElapsedMilliseconds/1000;
        if(route!=null&&effects.ElapsedMilliseconds-linkedAt>=310)route=null;
        if(notice!=null&&effects.ElapsedMilliseconds>=noticeEnd){notice=null;repaint=true;}
        SyncClock();
        if(repaint)Invalidate();
    }
    void NewGame(int difficulty){
        level=difficulty;cell=new[]{84,66,56}[level];
        board=new LinkBoard(level,random);
        started=paused=false;pending=hot=down=None;
        hints=mixes=0;watch.Reset();ClearMarks();SyncClock();Invalidate();
    }
    void ClearMarks(){selected=hintA=hintB=None;route=null;notice=null;}
    void Notify(string text){notice=text;noticeEnd=effects.ElapsedMilliseconds+2100;}
    void Choose(int id){
        route=null;notice=null;
        if(id==selected){ClearMarks();return;}
        if(id!=hintA&&id!=hintB)hintA=hintB=None;
        if(selected==None||board.Tiles[selected]!=board.Tiles[id]){selected=id;return;}
        var path=board.Path(selected,id);
        if(path==null){selected=id;Notify("这对水果被挡住了，试试别的路线");return;}
        board.Match(selected,id);
        ClearMarks();route=path;linkedAt=effects.ElapsedMilliseconds;
        int a,b;
        if(!Won&&!board.FindPair(out a,out b)){
            board.Shuffle();Notify("没有可连的水果，已自动洗牌");
        }
    }
    void Act(int id){
        if(id==None)return;
        if(id==Back){leave();return;}
        if(pending>=0){
            if(id==Accept){NewGame(pending);return;}
            if(id==Cancel)pending=None;
        }else if(id==Restart||id>=Easy&&id<Easy+3){
            int target=id==Restart?level:id-Easy;
            if(id!=Restart&&target==level)return;
            if(!started||Won){NewGame(target);return;}
            pending=target;route=null;
        }else if(paused){
            if(id==Pause||id==Accept)paused=false;
        }else if(Won){
            if(id==Accept)NewGame(level);
            else if(id==Cancel&&level<2)NewGame(level+1);
            return;
        }else if(id==Pause){
            if(started){paused=true;route=null;}
        }else if(id==Hint||id==Mix||id>=0&&board.Tiles[id]>=0){
            started=true;
            if(id==Hint){
                ClearMarks();
                if(board.FindPair(out hintA,out hintB)){hints++;Notify("点击两块金色的水果牌");}
            }else if(id==Mix){
                ClearMarks();board.Shuffle();mixes++;Notify("已重新排列剩余水果");
            }else Choose(id);
        }
        SyncClock();Invalidate();
    }
    Rectangle Box(int id){
        if(id>=0)return new Rectangle(LeftEdge+id%board.Cols*cell,TopEdge+id/board.Cols*cell,cell,cell);
        switch(id){
            case Back:return new Rectangle(21,14,110,38);
            case Restart:return new Rectangle(642,14,96,38);
            case Hint:return new Rectangle(436,70,94,36);
            case Mix:return new Rectangle(540,70,94,36);
            case Pause:return new Rectangle(644,70,94,36);
            case Accept:return new Rectangle(pending<0&&(paused||level==2)?W/2-82:W/2+9,Middle+37,164,44);
            case Cancel:return new Rectangle(W/2-173,Middle+37,164,44);
            default:return new Rectangle(363+(id-Easy)*86,15,85,36);
        }
    }
    bool Disabled(int id){
        if(id==Hint||id==Mix)return paused||Won;
        if(id==Pause)return !started||Won;
        return id==Easy+level;
    }
    int Hit(Point point){
        var p=new Point((int)(point.X/Zoom),(int)(point.Y/Zoom));
        if(Dialog){
            if(Box(Accept).Contains(p))return Accept;
            if((pending>=0||Won&&level<2)&&Box(Cancel).Contains(p))return Cancel;
            if(pending>=0)return None;
        }
        for(int id=Back;id>=Easy;id--){
            if(Box(id).Contains(p)&&!Disabled(id))return id;
        }
        if(Dialog)return None;
        int x=p.X-LeftEdge,y=p.Y-TopEdge;
        if(x<0||y<0||x>=board.Cols*cell||y>=board.Rows*cell)return None;
        int tile=y/cell*board.Cols+x/cell;
        return board.Tiles[tile]<0?None:tile;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Right&&!Dialog){ClearMarks();Invalidate();return;}
        if(e.Button==MouseButtons.Left){down=Hit(e.Location);Invalidate();}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);int id=down;down=None;
        if(e.Button==MouseButtons.Left&&id==Hit(e.Location))Act(id);
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);int id=Hit(e.Location);
        if(hot==id)return;
        hot=id;Cursor=hot==None?Cursors.Default:Cursors.Hand;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=None;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(!Capture&&down!=None){down=None;Invalidate();}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        int id=key==Keys.Escape?(pending>=0?Cancel:Back):key==Keys.P?Pause:
            key==Keys.H?Hint:key==Keys.S?Mix:key==Keys.F2?Restart:key==Keys.Enter&&Dialog?Accept:None;
        if(id==None)return base.ProcessCmdKey(ref msg,key);
        if((msg.LParam.ToInt64()&0x40000000L)==0)Act(id);
        return true;
    }
}

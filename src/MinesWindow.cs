using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

sealed partial class MinesWindow : GameWindow, IMiniGame {
    const int Back=-2,Pause=-3,Restart=-4,PickLevel=-7,Confirm=-8,Cancel=-9;
    const int BoardY=190,Inset=28;
    readonly Timer timer=new Timer{Interval=250};
    readonly Stopwatch watch=new Stopwatch();
    readonly Random rng;
    readonly Action leave;
    readonly bool testing;
    readonly string file;
    MineField board;
    long saved,displayed;
    long[] best=new long[3];
    int cell,w,h,hot=-1,down=-1,pending=-1;
    MouseButtons button;
    bool paused,failed,record,dirty;
    string notice;
    float ScaleFactor {get{return Math.Min(ClientSize.Width/(float)w,ClientSize.Height/(float)h);}}
    long Millis {get{return saved+watch.ElapsedMilliseconds;}}
    bool Playing {get{return board.Started&&!board.Finished;}}
    public MinesWindow(Action back,bool test){
        leave=back;testing=test;rng=test?new Random(49):new Random();
        Text="扫雷    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        DoubleBuffered=true;KeyPreview=true;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
        if(test){Opacity=0;ShowInTaskbar=false;}
        string root=test?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader");
        file=Path.Combine(root,"mines.dat");
        if(!test&&File.Exists(file)){
            try{
                long ms;long[] times;
                board=MineField.Load(file,rng,out ms,out times);best=times;saved=ms;
            }catch(Exception){notice="未能读取存档，已打开新棋盘。";}
        }
        if(board==null)board=new MineField(0,rng);
        paused=Playing;
        Fit(true);
        timer.Tick+=delegate{
            if(displayed!=Millis/1000){displayed=Millis/1000;Invalidate();}
        };
        Deactivate+=delegate{down=hot=-1;SyncTimer(false);Save();Invalidate();};
        Activated+=delegate{SyncTimer(true);};
        Resize+=delegate{SyncTimer(WindowState!=FormWindowState.Minimized&&ContainsFocus);};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    void Fit(bool first){
        cell=new[]{52,36,32}[board.Level];
        w=Inset*2+board.Cols*cell;h=BoardY+board.Rows*cell+90;
        var area=(first?Screen.PrimaryScreen:Screen.FromControl(this)).WorkingArea;
        var center=first?new Point(area.Left+area.Width/2,area.Top+area.Height/2):new Point(Left+Width/2,Top+Height/2);
        float zoom=Math.Min(Ui.Dpi,Math.Min((area.Width-32f)/w,(area.Height-Ui.Px(64))/(float)h));
        ClientSize=new Size((int)Math.Round(w*zoom),(int)Math.Round(h*zoom));
        Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,center.X-Width/2)),
                           Math.Max(area.Top,Math.Min(area.Bottom-Height,center.Y-Height/2)));
    }
    void SyncTimer(bool active){
        if(!testing&&active&&Visible&&WindowState!=FormWindowState.Minimized&&Playing&&!paused&&pending<0){
            watch.Start();timer.Start();dirty=true;
        }else{watch.Stop();timer.Stop();}
    }
    void Save(){
        if(!dirty)return;
        try{board.Save(file,Millis,best);failed=dirty=false;}
        catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        SyncTimer(true);Invalidate();
    }
    public void Conceal(){down=hot=-1;SyncTimer(false);Save();Hide();}
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){SyncTimer(false);Save();timer.Dispose();}
        base.Dispose(disposing);
    }
    void New(int level){
        watch.Reset();saved=displayed=0;
        board=new MineField(level,rng);
        pending=hot=down=-1;record=paused=false;dirty=true;notice=null;
        Fit(false);SyncTimer(false);Save();Invalidate();
    }
    void AskNew(int level){
        if(Playing||!board.Started&&board.Flags>0){pending=level;SyncTimer(false);Invalidate();}
        else New(level);
    }
    Rectangle Rect(int id){
        if(id>=0)return new Rectangle(Inset+id%board.Cols*cell,BoardY+id/board.Cols*cell,cell,cell);
        if(id==Back)return new Rectangle(16,13,112,38);
        if(id==Restart)return new Rectangle(w-111,13,95,38);
        if(id==Pause)return new Rectangle(w-187,13,70,38);
        if(id==Cancel)return new Rectangle(w/2-158,h/2+33,148,43);
        if(id==Confirm)return new Rectangle(w/2+10,h/2+33,148,43);
        int segment=(w-2*Inset)/3;
        return new Rectangle(Inset+(id-PickLevel)*segment+3,73,segment-6,37);
    }
    int Hit(Point pt){
        if(ScaleFactor<=0)return -1;
        Point p=new Point((int)(pt.X/ScaleFactor),(int)(pt.Y/ScaleFactor));
        if(pending>=0)return Rect(Confirm).Contains(p)?Confirm:Rect(Cancel).Contains(p)?Cancel:-1;
        for(int k=Back;k>=PickLevel;k--)if(Rect(k).Contains(p))return k;
        if(p.X<Inset||p.Y<BoardY||p.X>=w-Inset||p.Y>=BoardY+cell*board.Rows)return -1;
        return (p.Y-BoardY)/cell*board.Cols+(p.X-Inset)/cell;
    }
    void Act(int id,MouseButtons key){
        if(id==-1)return;
        if(id<0&&key!=MouseButtons.Left)return;
        if(pending>=0){
            if(id==Confirm)New(pending);
            if(id==Cancel){pending=-1;SyncTimer(true);Invalidate();}
            return;
        }
        if(id==Back){leave();return;}
        if(id==Restart){AskNew(board.Level);return;}
        if(id>=PickLevel&&id<Restart){
            int level=id-PickLevel;if(level!=board.Level)AskNew(level);return;
        }
        if(id==Pause||id>=0&&paused){
            if(Playing){paused=!paused;SyncTimer(true);Invalidate();}
            return;
        }
        if(id<0||board.Finished)return;
        notice=null;
        bool changed=false;
        if(key==MouseButtons.Right)changed=board.Mark(id);
        else if(key==MouseButtons.Left||key==MouseButtons.Middle&&board.Open[id]){
            if(board.Open[id]&&board.Number[id]!=board.AdjacentFlags(id))notice="相邻旗数和数字相等时，可快速翻开周围格子。";
            else if(board.Flag[id])notice="请先右键取消这里的旗子。";
            else changed=board.Reveal(id);
        }
        if(changed){
            dirty=true;SyncTimer(true);
            if(board.Finished){
                int level=board.Level;
                if(board.Won&&(best[level]==0||Millis<best[level])){
                    best[level]=Math.Max(1,Millis);record=true;
                }
                Save();
            }
        }
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);down=Hit(e.Location);button=e.Button;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        int id=down;down=-1;
        if(id==Hit(e.Location)&&button==e.Button)Act(id,button);
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture&&down!=-1){down=-1;Invalidate();}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        int id=Hit(e.Location);if(id==hot)return;
        hot=id;Cursor=id==-1||id>=0&&board.Finished?Cursors.Default:Cursors.Hand;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=-1;Invalidate();}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape){Act(pending>=0?Cancel:Back,MouseButtons.Left);return true;}
        if(key==Keys.Enter&&pending>=0){Act(Confirm,MouseButtons.Left);return true;}
        if(key==Keys.P||key==Keys.F2){
            if((msg.LParam.ToInt64()&0x40000000L)==0)Act(key==Keys.P?Pause:Restart,MouseButtons.Left);
            return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}


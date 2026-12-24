using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

sealed partial class SudokuWindow : GameWindow,IMiniGame {
    const int W=860,H=682,X0=28,Y0=93,Cell=60;
    const int None=-1,Back=-2,New=-3,Pause=-4,Pencil=-5,Erase=-6,Undo=-7,
        Hint=-8,CheckBoard=-9,Easy=-12,Accept=-13,Cancel=-14,Digit=81;
    static readonly string[] Levels={"入门","标准","挑战"};
    readonly Action leave;
    readonly bool testing;
    readonly string file;
    readonly Random random;
    readonly Stopwatch clock=new Stopwatch();
    readonly Timer pulse=new Timer{Interval=250};
    SudokuGame game;
    long elapsed,shown;
    int hot=None,down=None,pending=None;
    bool paused,pencil,checking,celebrate,dirty,failed;
    string notice;
    long Millis {get{return elapsed+clock.ElapsedMilliseconds;}}
    float Zoom {get{return Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);}}
    bool Playing {get{return game.Started&&!game.Complete;}}
    bool Dialog {get{return pending>=0||paused||celebrate;}}
    public SudokuWindow(Action back,bool test){
        leave=back;testing=test;random=test?new Random(173):new Random();
        Text="数独    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;DoubleBuffered=KeyPreview=true;
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-Ui.Px(64))/(float)H,(area.Width-32f)/W));
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        if(test){Opacity=0;ShowInTaskbar=false;}
        string root=test?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader");
        file=Path.Combine(root,"sudoku.dat");
        if(!test&&File.Exists(file)){
            try{
                long ms;game=SudokuGame.Load(file,out ms);elapsed=ms;
                paused=Playing;celebrate=game.Complete;
            }catch(Exception e){
                if(!(e is IOException||e is UnauthorizedAccessException||e is InvalidDataException))throw;
                notice="上次存档无法读取，已打开新题";
            }
        }
        if(game==null)game=new SudokuGame(new SudokuPuzzle(0,random));
        pulse.Tick+=delegate{
            long second=Millis/1000;
            if(shown!=second){shown=second;Invalidate();}
        };
        Deactivate+=delegate{SuspendGame();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)SuspendGame();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    void Save(){
        if(!dirty)return;
        try{game.Save(file,Millis);dirty=failed=false;}
        catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
    }
    void Sync(){
        bool running=Visible&&WindowState!=FormWindowState.Minimized&&Playing&&!Dialog;
        if(running){clock.Start();dirty=true;}else clock.Stop();
        pulse.Enabled=running;
        Invalidate();
    }
    void SuspendGame(){
        hot=down=None;paused=Playing;
        Sync();Save();
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        Sync();
    }
    public void Conceal(){SuspendGame();Hide();}
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){clock.Stop();Save();pulse.Dispose();}
        base.Dispose(disposing);
    }
    void Begin(int level){
        game=new SudokuGame(new SudokuPuzzle(level,random));
        pending=hot=down=None;paused=celebrate=pencil=checking=false;notice=null;
        elapsed=shown=0;clock.Reset();dirty=true;Save();Sync();
    }
    void SelectCell(int i){
        game.Selected=i;notice=null;
        if(Playing)dirty=true;
    }
    void UpdateGame(){
        dirty=true;checking=false;
        if(game.Complete){celebrate=true;clock.Stop();Save();}
        else if(game.Missing==0){checking=true;notice="已经填满，红色数字需要修改";}
    }
    void Edit(int digit){
        int i=game.Selected;
        if(game.Given[i]!=0){notice="深色数字是题目给定的，请选择其他格子";return;}
        if(pencil&&digit!=0&&game.Values[i]!=0){notice="先擦除已填的数字，再添加笔记";return;}
        notice=null;
        if(game.Enter(digit,pencil)){
            UpdateGame();
            if(digit!=0&&!pencil&&game.Conflict(i))notice="同一行、列或宫内不能重复填 "+digit;
        }
    }
    void CheckEntries(){
        int wrong=0;
        for(int i=0;i<81;i++)if(game.Wrong(i))wrong++;
        checking=true;
        notice=wrong==0?"目前填入的数字都正确":"有 "+wrong+" 格需要修改，已用红色标出";
    }
    bool Available(int id){
        if(pending>=0)return id==Accept||id==Cancel;
        if(id==Back||id==New||id>=Easy&&id<Easy+3)return id!=Easy+game.Level;
        if(id==Pause)return Playing;
        if(id==Accept||id==Cancel)return id==Accept?Dialog:celebrate;
        if(Dialog||game.Complete)return false;
        if(id==Undo)return game.CanUndo;
        if(id==Erase)return game.Given[game.Selected]==0&&(game.Values[game.Selected]!=0||game.Notes[game.Selected]!=0);
        return true;
    }
    void Act(int id){
        if(id==None||!Available(id))return;
        if(id==Back){leave();return;}
        if(id==New||id>=Easy&&id<Easy+3){
            int level=id==New?game.Level:id-Easy;
            if(!Playing){Begin(level);return;}
            pending=level;
        }else if(id==Accept){
            if(pending>=0||celebrate){Begin(pending>=0?pending:game.Level);return;}
            paused=false;
        }else if(id==Cancel){pending=None;celebrate=false;}
        else if(id==Pause)paused=!paused;
        else if(id==Pencil){pencil=!pencil;notice=null;}
        else if(id==CheckBoard)CheckEntries();
        else if(id==Hint){notice=game.Hint();UpdateGame();}
        else if(id==Undo){game.Undo();notice=null;UpdateGame();}
        else if(id==Erase)Edit(0);
        else if(id>=Digit)Edit(id-Digit+1);
        else if(id>=0)SelectCell(id);
        Sync();
        if(paused)Save();
    }
    Rectangle Box(int id){
        if(id>=Digit){
            int n=id-Digit;return new Rectangle(598+n%3*81,207+n/3*77,72,68);
        }
        if(id>=0)return new Rectangle(X0+id%9*Cell,Y0+id/9*Cell,Cell,Cell);
        switch(id){
            case Back:return new Rectangle(23,18,117,42);
            case New:return new Rectangle(716,18,116,42);
            case Pause:return new Rectangle(742,93,90,42);
            case Pencil:return new Rectangle(598,451,112,51);
            case Erase:return new Rectangle(720,451,112,51);
            case Undo:return new Rectangle(598,514,112,51);
            case Hint:return new Rectangle(720,514,112,51);
            case CheckBoard:return new Rectangle(598,577,234,56);
            case Accept:return new Rectangle(paused&&pending<0?W/2-85:W/2+8,H/2+39,170,45);
            case Cancel:return new Rectangle(W/2-178,H/2+39,170,45);
            default:return new Rectangle(381+(id-Easy)*95,20,94,38);
        }
    }
    int Hit(Point location){
        var p=new Point((int)(location.X/Zoom),(int)(location.Y/Zoom));
        if(Dialog){
            if(Available(Accept)&&Box(Accept).Contains(p))return Accept;
            if(Available(Cancel)&&Box(Cancel).Contains(p))return Cancel;
            if(pending>=0)return None;
        }
        for(int id=Back;id>=Easy;id--)if(Box(id).Contains(p)&&Available(id))return id;
        if(Dialog||game.Complete)return None;
        if(p.X>=X0&&p.X<X0+9*Cell&&p.Y>=Y0&&p.Y<Y0+9*Cell)
            return (p.Y-Y0)/Cell*9+(p.X-X0)/Cell;
        for(int i=Digit;i<Digit+9;i++)if(Box(i).Contains(p))return i;
        return None;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        down=Hit(e.Location);Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);int id=down;down=None;
        if(e.Button==MouseButtons.Left&&id==Hit(e.Location))Act(id);
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(!Capture&&down!=None){down=None;Invalidate();}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);int id=Hit(e.Location);if(hot==id)return;
        hot=id;Cursor=hot==None?Cursors.Default:Cursors.Hand;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=None;Invalidate();}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        int id=None;
        if(key>=Keys.D1&&key<=Keys.D9)id=Digit+key-Keys.D1;
        else if(key>=Keys.NumPad1&&key<=Keys.NumPad9)id=Digit+key-Keys.NumPad1;
        else if(key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down){
            int x=game.Selected%9,y=game.Selected/9;
            if(key==Keys.Left)x--;if(key==Keys.Right)x++;
            if(key==Keys.Up)y--;if(key==Keys.Down)y++;
            if(x>=0&&x<9&&y>=0&&y<9)Act(y*9+x);
            return true;
        }else if(key==Keys.Escape)id=pending>=0?Cancel:Back;
        else if(key==Keys.Enter&&Dialog)id=Accept;
        else if(key==Keys.N||key==Keys.Space)id=Pencil;
        else if(key==Keys.Delete||key==Keys.Back||key==Keys.D0||key==Keys.NumPad0)id=Erase;
        else if(key==(Keys.Control|Keys.Z)||key==Keys.U)id=Undo;
        else if(key==Keys.P)id=Pause;
        else if(key==Keys.H)id=Hint;
        else if(key==Keys.C)id=CheckBoard;
        else if(key==Keys.F2)id=New;
        if(id==None)return base.ProcessCmdKey(ref msg,key);
        if((msg.LParam.ToInt64()&0x40000000L)==0)Act(id);
        return true;
    }
}

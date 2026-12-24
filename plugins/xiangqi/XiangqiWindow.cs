using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class XiangqiWindow : GameWindow,IMiniGame {
    const int W=896,H=718,Grid=64,X0=60,Y0=71,TravelMs=170,FlipMs=220;
    const int None=-1,Back=-2,Undo=-3,Hint=-4,New=-5,Cancel=-6,Start=-7,
        PlayRed=-8,PlayBlack=-9,Easy=-12,Classic=-13,CoveredMode=-14;
    static readonly string[] Levels={"入门","进阶","高手"};
    readonly Action leave;
    readonly bool testing;
    readonly System.Windows.Forms.Timer frames=new System.Windows.Forms.Timer{Interval=16};
    readonly Stopwatch motion=new Stopwatch();
    readonly Random random=new Random();
    XiangqiMatch game=new XiangqiMatch();
    CancellationTokenSource search;
    bool playerRed=true,pickRed,setup,pickJieqi;
    int level=1,pickLevel,selected=None,hot=None,down=None,scroll;
    XiangqiMove? advice;
    string message;
    float Zoom {get{return Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);}}
    bool MyTurn {get{return game.Red==playerRed&&!game.Over;}}
    bool CanUndo {get{return game.Steps.Count>(playerRed?0:1);}}
    bool InView {get{return Visible&&WindowState!=FormWindowState.Minimized&&!setup&&!IsDisposed;}}
    int HistoryRows {get{return game.Jieqi?5:8;}}
    bool Revealing {get{return motion.IsRunning&&game.Steps.Count>0&&game.Steps[game.Steps.Count-1].Revealed!=0;}}
    int MaxScroll {get{return Math.Max(0,(game.Steps.Count+1)/2-HistoryRows);}}
    public XiangqiWindow(Action back,bool test){
        leave=back;testing=test;
        Text="单机象棋    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
        DoubleBuffered=KeyPreview=true;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-Ui.Px(64))/(float)H,(area.Width-32f)/W));
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        if(test){Opacity=0;ShowInTaskbar=false;}
        frames.Tick+=delegate{
            if(motion.ElapsedMilliseconds>=TravelMs+(Revealing?FlipMs:0))EndMotion();
            Invalidate();
        };
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)SuspendPlay();else ResumePlay();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        ResumePlay();Invalidate();
    }
    public void Conceal(){SuspendPlay();Hide();}
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){StopSearch();frames.Dispose();}
        base.Dispose(disposing);
    }
    void EndMotion(){frames.Stop();motion.Reset();}
    void SuspendPlay(){down=hot=None;StopSearch();EndMotion();}
    void ResumePlay(){
        if(InView&&!MyTurn&&!game.Over&&search==null)Think(false);
    }
    void StopSearch(){
        var previous=search;search=null;
        if(previous!=null)previous.Cancel();
    }
    // Vary the computer's opening. Against a central cannon, develop a horse
    // or answer with a central cannon on either flank.
    XiangqiMove? Opening(){
        if(game.Steps.Count==0){
            var starts=new[]{new XiangqiMove(70,67),new XiangqiMove(60,51),
                new XiangqiMove(83,67),new XiangqiMove(88,69)};
            return starts[random.Next(starts.Length)];
        }
        if(game.Steps.Count==1&&game.Board[67]==6){
            var replies=new[]{new XiangqiMove(7,24),new XiangqiMove(1,20),
                new XiangqiMove(19,22),new XiangqiMove(25,22)};
            return replies[random.Next(replies.Length)];
        }
        return null;
    }
    // Only commit a result if the same request still owns this position.
    async void Think(bool hint){
        var work=new CancellationTokenSource();
        search=work;
        var token=work.Token;
        var snapshot=(int[])game.Board.Clone();
        bool red=game.Red;int strength=hint?1:level;
        var elapsed=Stopwatch.StartNew();
        try{
            XiangqiMove move;
            if(game.Jieqi){
                // A hint takes the human's perspective. No private layout enters the search.
                var redPool=game.Pool(true,red);
                var blackPool=game.Pool(false,red);
                move=await Task.Run(()=>JieqiAI.Choose(snapshot,red,redPool,blackPool,strength,token),token);
            }else{
                XiangqiMove? opening=hint?null:Opening();
                move=opening.HasValue&&game.Allows(opening.Value.From,opening.Value.To)
                    ?opening.Value:await Task.Run(()=>XiangqiAI.Choose(snapshot,red,strength,token),token);
            }
            int wait=(hint?150:450)-(int)elapsed.ElapsedMilliseconds;
            if(wait>0)await Task.Delay(wait,token);
            if(work!=search||!InView)return;
            search=null;
            if(hint){
                selected=move.From;advice=move;Invalidate();
            }else Commit(move);
        }catch(OperationCanceledException){
            // Hiding, undoing and starting a new round all cancel the old position.
        }finally{
            if(work==search)search=null;
            work.Dispose();
        }
    }
    void ClearSelection(){selected=None;advice=null;message=null;}
    void Commit(XiangqiMove move){
        if(!game.Play(move))return;
        ClearSelection();scroll=0;
        motion.Restart();frames.Start();
        ResumePlay();Invalidate();
    }
    void Pick(int square){
        if(!MyTurn)return;
        StopSearch();EndMotion();advice=null;message=null;
        int piece=game.Board[square];
        if(piece!=0&&(piece>0)==playerRed){
            selected=selected==square?None:square;
            if(selected>=0&&!game.Legal.Exists(m=>m.From==selected))
                message=game.Check?"这枚棋子不能解将":"这枚棋子暂无可走位置";
        }else if(selected>=0){
            if(game.Allows(selected,square))Commit(new XiangqiMove(selected,square));
            else message=game.Check?"请先解除将军":"请选择标记的落点";
        }
    }
    void Act(int id){
        if(id==None)return;
        if(setup){
            if(id==Cancel){setup=false;ResumePlay();}
            else if(id==Classic||id==CoveredMode)pickJieqi=id==CoveredMode;
            else if(id==PlayRed||id==PlayBlack)pickRed=id==PlayRed;
            else if(id>=Easy&&id<Easy+3)pickLevel=id-Easy;
            else if(id==Start){
                setup=false;game=pickJieqi?new XiangqiMatch(random):new XiangqiMatch();level=pickLevel;playerRed=pickRed;
                ClearSelection();scroll=0;ResumePlay();
            }
        }else if(id==Back){SuspendPlay();leave();return;}
        else if(id==New){
            SuspendPlay();pickRed=playerRed;pickLevel=level;pickJieqi=game.Jieqi;setup=true;
        }else if(id==Undo&&CanUndo){
            StopSearch();EndMotion();ClearSelection();game.UndoTurn(playerRed);scroll=0;
        }else if(id==Hint&&MyTurn&&search==null){
            EndMotion();ClearSelection();Think(true);
        }else if(id>=0)Pick(id);
        Invalidate();
    }
    Point Center(int square){
        int i=playerRed?square:89-square;
        return new Point(X0+i%9*Grid,Y0+i/9*Grid);
    }
    Rectangle Box(int id){
        switch(id){
            case Back:return new Rectangle(635,20,116,40);
            case Undo:return new Rectangle(640,533,111,46);
            case Hint:return new Rectangle(763,533,111,46);
            case New:return new Rectangle(640,594,234,50);
            case Classic:return new Rectangle(257,180,185,44);
            case CoveredMode:return new Rectangle(454,180,185,44);
            case PlayRed:return new Rectangle(257,351,185,44);
            case PlayBlack:return new Rectangle(454,351,185,44);
            case Cancel:return new Rectangle(257,538,185,46);
            case Start:return new Rectangle(454,538,185,46);
            default:return new Rectangle(257+(id-Easy)*131,446,120,44);
        }
    }
    bool EnabledButton(int id){return id==Hint?MyTurn&&search==null:id!=Undo||CanUndo;}
    int Hit(Point location){
        var p=new Point((int)(location.X/Zoom),(int)(location.Y/Zoom));
        for(int id=setup?Cancel:Back;id>=(setup?CoveredMode:New);id--)
            if(Box(id).Contains(p)&&EnabledButton(id))return id;
        if(setup||!MyTurn)return None;
        int x=(int)Math.Round((p.X-X0)/(double)Grid),y=(int)Math.Round((p.Y-Y0)/(double)Grid);
        if(x<0||x>8||y<0||y>9)return None;
        int i=playerRed?y*9+x:89-y*9-x;
        return selected>=0||down>=0||game.Board[i]*(playerRed?1:-1)>0?i:None;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Right&&!setup&&MyTurn){StopSearch();ClearSelection();}
        down=e.Button==MouseButtons.Left?Hit(e.Location):None;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        int id=down,target=Hit(e.Location);down=None;
        if(e.Button==MouseButtons.Left&&id!=None){
            if(target==id)Act(id);
            else if(id>=0&&target>=0&&game.Allows(id,target)){
                StopSearch();Commit(new XiangqiMove(id,target));
            }
        }
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(!Capture&&down!=None){down=None;Invalidate();}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        int id=Hit(e.Location);if(id==hot)return;
        hot=id;Cursor=hot==None?Cursors.Default:Cursors.Hand;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=None;Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e){
        base.OnMouseWheel(e);if(setup)return;
        scroll=Math.Max(0,Math.Min(MaxScroll,scroll+Math.Sign(e.Delta)));Invalidate();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        int id=key==Keys.Escape?(setup?Cancel:Back):key==Keys.Enter&&setup?Start:
            key==Keys.F2?New:key==Keys.H?Hint:key==Keys.U||key==(Keys.Control|Keys.Z)?Undo:None;
        if(id==None)return base.ProcessCmdKey(ref msg,key);
        if((msg.LParam.ToInt64()&0x40000000L)==0)Act(id);
        return true;
    }
}

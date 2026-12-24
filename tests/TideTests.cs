using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using Mode=TideGame.Mode;
partial class Launcher {
    void TestTide(){
        OpenFolder();
        int index=games.FindIndex(x=>x.Name=="星潮弹珠");
        Require(index>=0,"registered");
        var box=GameRect(index);
        Run(Hit(new Point((box.X+51)*Width/W,(box.Y+31)*Height/H)));
        Require(inGame&&activeGame==tide&&tide.Visible,"launch tide");
        tide.CheckBoard();
        ToggleDesktop();Require(!tide.Visible&&tide.Waiting,"tide hide");
        ToggleDesktop();Require(tide.Visible&&tide.Waiting,"tide reveal");
        tide.Close();Require(!inGame&&folderOpen,"tide return folder");
        RunFolder(GameKey+index);Require(tide.Waiting,"preserve tide");ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tide.log"),"PASS 3 tracks, mouse, swap, shot, collision, join cascade, slowdown, miss, loss, retry, clear, campaign, pause and folder.");
    }
}
partial class TideWindow {
    public bool Waiting {get{return game.State==Mode.Pause;}}
    void Check(bool v,string name){if(!v)throw new Exception("Tide "+name);}
    void CaptureTide(string name){
        using(var b=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(b))Render(g);
            b.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    void ClickTide(PointF p,MouseButtons button){
        OnMouseDown(new MouseEventArgs(button,1,(int)(p.X*ClientSize.Width/W),(int)(p.Y*ClientSize.Height/H),0));
    }
    void TickMany(int n){for(int i=0;i<n;i++)game.Step(1.0/180);}
    void SetupMatch(int[] colors){
        game.Balls.Clear();
        for(int i=0;i<colors.Length;i++)game.Balls.Add(new TideGame.Orb(colors[i],210+i*TideGame.Pitch));
        game.Current=0;game.Next=1;
    }
    public void CheckBoard(){
        for(int level=0;level<3;level++){
            if(level>0)Begin(level,0);
            CaptureTide("tide"+level);
            Check(game.State==Mode.Ready&&game.Remaining>800,"track");
            foreach(var p in game.Path.Points){
                double x=p.X-520,y=p.Y-365;
                Check(x*x+y*y>10000&&p.X>27&&p.X<1013&&p.Y>102&&p.Y<625,"clearance");
            }
            int prev=game.Current,next=game.Next;
            ClickTide(new Point(330,350),MouseButtons.Right);
            Check(game.Current==next&&game.Next==prev,"swap");
            Command(Swap);
            SetupMatch(new[]{0,0});
            ClickTide(game.Position(1),MouseButtons.Left);
            Check(game.Flight==0&&game.State==Mode.Play,"fire");
            TickMany(8);var old=game.Shot;
            Command(PauseKey);TickMany(40);Check(game.Shot==old&&Waiting,"pause flight");
            Command(PauseKey);TickMany(180);
            Check(game.State==Mode.Clear&&game.Score==300+1000*(level+1),"clear level "+level);
            int score=game.Score;Command(ContinueKey);
            Check(game.Level==(level+1)%3&&game.Score==(level==2?0:score),"next level");
        }
        Begin(0,100);
        SetupMatch(new[]{1,1,0,0,1,2});ClickTide(game.Position(2),MouseButtons.Left);
        TickMany(146);
        Check(game.Score==1000&&game.Balls.Count==1&&game.Slow>3,"combo "+game.Score);
        Check(game.Current==2&&game.Next==2,"ammo refresh");
        game.Aim=0;game.Fire();TickMany(110);Check(game.Flight<0&&game.Balls.Count==1,"miss");
        game.Balls[0].S=game.Path.Length-.01;TickMany(8);
        Check(game.State==Mode.Lost,"loss");
        Command(Reset);Check(game.Score==100&&game.State==Mode.Ready,"retry");
        game.Fire();TickMany(18);
    }
}

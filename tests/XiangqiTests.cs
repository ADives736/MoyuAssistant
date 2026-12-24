using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void TestXiangqi(){
        var log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"xiangqi.log");
        File.WriteAllText(log,"Testing");
        XiangqiRulesTests.Run();
        JieqiRulesTests.Run();
        OpenFolder();Shot(this,"xiangqi-folder");
        int i=games.FindIndex(a=>a.Name=="单机象棋");
        Require(i>=0,"xiangqi registration");
        var box=GameRect(i);
        Run(Hit(new Point((box.X+51)*Width/W,(box.Y+32)*Height/H)));
        Require(xiangqi!=null&&activeGame==xiangqi&&xiangqi.Visible&&!Visible,"xiangqi launch");
        xiangqi.OpeningTest();
        ToggleDesktop();Require(!xiangqi.Visible&&xiangqi.Parked,"xiangqi hide during search");
        ToggleDesktop();Require(xiangqi.Visible,"xiangqi restore");
        xiangqi.ResponseTest();
        xiangqi.Close();Require(folderOpen&&Visible&&!inGame,"xiangqi close to folder");
        RunFolder(GameKey+i);Require(xiangqi.Reopened,"xiangqi restore position");
        xiangqi.EndingTest();
        xiangqi.TestDeal();
        ToggleDesktop();Require(!xiangqi.Visible&&xiangqi.Parked,"jieqi hide during reply");
        ToggleDesktop();xiangqi.TestReveal();
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(log,"PASS classic and jieqi rules, hidden captures, AI, notation, hint, reveal, reply, hide, undo, restart, both sides, draw, mate and navigation");
    }
}

partial class XiangqiWindow {
    void Verify(bool ok,string why){if(!ok)throw new Exception("Xiangqi "+why);}
    void SaveShot(string name){
        using(var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(bitmap))Render(g);
            bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"xiangqi-"+name+".png"));
        }
    }
    MouseEventArgs At(int id){
        Rectangle r=Box(id);
        Point p=id>=0?Center(id):new Point(r.X+r.Width/2,r.Y+r.Height/2);
        return new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(p.X*Zoom),(int)Math.Round(p.Y*Zoom),0);
    }
    void Tap(int id){
        var e=At(id);Verify(Hit(e.Location)==id,"hit "+id);
        OnMouseDown(e);OnMouseUp(e);
    }
    void WaitTurn(){
        var timer=Stopwatch.StartNew();
        while((search!=null||motion.IsRunning)&&timer.ElapsedMilliseconds<6000){
            Application.DoEvents();System.Threading.Thread.Sleep(5);
        }
        Verify(search==null&&!motion.IsRunning,"search and animation completed");
    }
    public bool Parked {get{return search==null&&game.Steps.Count==1;}}
    public bool Reopened {get{return MyTurn&&game.Steps.Count==1&&!playerRed;}}
    public void OpeningTest(){
        SaveShot("start");
        Tap(70);Verify(selected==70,"select cannon");SaveShot("selected");
        Tap(50);Verify(selected==70&&game.Steps.Count==0,"illegal move");
        Tap(69);Verify(game.Steps.Count==1&&game.Steps[0].Name=="炮二平三"&&search!=null,"cannon opening");
        Tap(Undo);Verify(MyTurn&&game.Board[70]==6&&search==null,"undo while thinking");
        Tap(Hint);WaitTurn();
        Verify(advice.HasValue&&game.Allows(selected,advice.Value.To),"legal hint");SaveShot("hint");
        OnMouseDown(new MouseEventArgs(MouseButtons.Right,1,10,10,0));
        Verify(!advice.HasValue&&selected==None,"right click cancel");
        OnMouseDown(At(70));OnMouseUp(At(67));Verify(game.Steps.Count==1&&search!=null,"drag");
    }
    public void ResponseTest(){
        WaitTurn();Verify(MyTurn&&game.Steps.Count==2,"one computer reply");SaveShot("reply");
        Tap(Undo);Verify(game.Steps.Count==0&&game.Board[70]==6,"take back full turn");
        Tap(New);Tap(PlayBlack);Tap(Easy);SaveShot("options");Tap(Cancel);
        Verify(playerRed&&game.Steps.Count==0&&level==1,"cancel");
        Tap(New);Tap(PlayBlack);Tap(Easy+2);Tap(Start);
        Verify(!playerRed&&level==2&&search!=null,"computer opens");
        Tap(New);Tap(Easy);Tap(Start);WaitTurn();
        Verify(Reopened&&level==0&&Center(4).Y>Center(85).Y&&!CanUndo,"new search replaces old");SaveShot("black");
        var m=game.Legal[0];Tap(m.From);Tap(m.To);WaitTurn();
        Verify(game.Steps.Count==3,"black and red response");Tap(Undo);Verify(Reopened,"black undo");
    }
    public void EndingTest(){
        Tap(New);Tap(PlayRed);Tap(Start);
        for(int i=0;i<2;i++){
            Verify(game.Play(new XiangqiMove(82,63))&&game.Play(new XiangqiMove(1,18))&&
                game.Play(new XiangqiMove(63,82))&&game.Play(new XiangqiMove(18,1)),"repetition");
        }
        Verify(game.Over&&game.Result.Contains("和棋"),"threefold draw");
        Tap(Undo);Verify(!game.Over&&game.Steps.Count==6,"undo draw");
        var b=new int[90];b[4]=-1;b[84]=1;b[12]=5;b[14]=5;b[21]=5;
        game=new XiangqiMatch(b,true);
        Tap(21);Tap(22);WaitTurn();
        Verify(game.Over&&game.Check&&game.Result.Contains("红方胜"),"checkmate");
        SaveShot("mate");Tap(New);Tap(Start);Verify(MyTurn&&!game.Over,"replay");
    }
}

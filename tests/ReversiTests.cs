using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void TestReversi(){
        var log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"reversi.log");
        File.WriteAllText(log,"Testing");
        ReversiRulesTests.Run();
        OpenFolder();Shot(this,"reversi-folder");
        int i=games.FindIndex(a=>a.Name=="黑白棋");
        Require(i>=0,"reversi registration");
        var box=GameRect(i);
        Run(Hit(new Point((box.X+51)*Width/W,(box.Y+32)*Height/H)));
        Require(reversi!=null&&activeGame==reversi&&reversi.Visible&&!Visible,"reversi launch");
        reversi.OpeningTest();
        ToggleDesktop();Require(!reversi.Visible&&reversi.Parked,"reversi hide during search");
        ToggleDesktop();Require(reversi.Visible,"reversi restore");
        reversi.ResponseTest();
        reversi.Close();Require(folderOpen&&Visible&&!inGame,"reversi close to folder");
        RunFolder(GameKey+i);Require(reversi.Reopened,"reversi restore position");
        reversi.EndingTest();
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(log,"PASS rules, bitboard AI, exact endgame, flip animation, hint, hide, undo, restart, both sides, forced pass, game over and navigation");
    }
}

partial class ReversiWindow {
    void Verify(bool ok,string why){if(!ok)throw new Exception("Reversi "+why);}
    void SaveShot(string name){
        using(var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(bitmap))Render(g);
            bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"reversi-"+name+".png"));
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
    int FirstLegal(){return ReversiRules.BitIndex(game.Legal&(~game.Legal+1));}
    public bool Parked {get{return search==null&&game.Steps.Count==1;}}
    public bool Reopened {get{return MyTurn&&game.Steps.Count==1&&!playerBlack;}}
    public void OpeningTest(){
        SaveShot("start");
        Tap(0);Verify(game.Steps.Count==0&&notice!=null,"illegal square ignored");
        Tap(19);Verify(game.Steps.Count==1&&game.Steps[0].Name=="D3"&&search!=null,"first move");
        Tap(Undo);Verify(MyTurn&&game.Steps.Count==0&&search==null&&game.Black==ReversiRules.InitialBlack,"undo while thinking");
        Tap(Hint);WaitTurn();
        Verify(advice>=0&&game.Allows(advice),"legal hint");SaveShot("hint");
        OnMouseDown(new MouseEventArgs(MouseButtons.Right,1,10,10,0));
        Verify(advice==None,"right click clears hint");
        Tap(19);Verify(game.Steps.Count==1&&search!=null,"move after hint");
    }
    public void ResponseTest(){
        WaitTurn();Verify(MyTurn&&game.Steps.Count==2,"one computer reply");SaveShot("reply");
        Tap(Undo);Verify(game.Steps.Count==0&&game.White==ReversiRules.InitialWhite,"take back full turn");
        Tap(New);Tap(PlayWhite);Tap(Easy);SaveShot("options");Tap(Cancel);
        Verify(playerBlack&&game.Steps.Count==0&&level==1,"cancel");
        Tap(New);Tap(PlayWhite);Tap(Easy+2);Tap(Start);
        Verify(!playerBlack&&level==2&&search!=null,"computer opens");
        Tap(New);Tap(Easy);Tap(Start);WaitTurn();
        Verify(Reopened&&level==0&&!CanUndo,"new search replaces old");SaveShot("white");
        Tap(FirstLegal());WaitTurn();
        Verify(game.Steps.Count==3,"white move and black response");Tap(Undo);Verify(Reopened,"white undo");
    }
    public void EndingTest(){
        Tap(New);Tap(PlayBlack);Tap(Start);Verify(MyTurn&&game.Steps.Count==0,"player opens");
        game=new ReversiMatch(1UL|(1UL<<56),(1UL<<1)|(1UL<<57),true);
        Tap(2);Verify(game.PassedLast&&game.BlackTurn&&MyTurn&&search==null&&!game.Over,"forced pass keeps player turn");
        WaitTurn();SaveShot("pass");
        Tap(58);WaitTurn();
        Verify(game.Over&&game.Result=="黑方胜","game over");SaveShot("over");
        Tap(Undo);Verify(!game.Over&&MyTurn&&game.Steps.Count==1,"undo game over");
        Tap(New);Tap(Start);Verify(MyTurn&&!game.Over,"replay");
    }
}

using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class Launcher {
    void TestSudoku(){
        string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sudoku.log");
        File.WriteAllText(log,"Testing");
        SudokuPuzzleTests.Run();
        OpenFolder();Shot(this,"sudoku-folder");
        int i=games.FindIndex(a=>a.Name=="数独");
        Require(i>=0,"sudoku registration");
        Rectangle r=GameRect(i);
        Run(Hit(new Point((r.X+51)*Width/W,(r.Y+32)*Height/H)));
        Require(sudoku!=null&&sudoku==activeGame&&sudoku.Visible&&!Visible,"sudoku launch");
        sudoku.TestEntry();
        ToggleDesktop();Require(!sudoku.Visible&&sudoku.Parked,"sudoku conceal");
        ToggleDesktop();Require(sudoku.Visible&&sudoku.Parked,"sudoku restore");
        sudoku.Close();Require(folderOpen&&Visible&&!inGame,"sudoku return");
        RunFolder(GameKey+i);Require(sudoku.Parked,"sudoku reopen");
        sudoku.TestSolve();
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(log,"PASS 3 difficulties, unique solutions, entry, pencil, undo, conflicts, hints, pause, persistence, completion and navigation");
    }
}

partial class SudokuWindow {
    public bool Parked {get{return paused&&!clock.IsRunning&&game.Started;}}
    void Verify(bool ok,string reason){if(!ok)throw new Exception("Sudoku "+reason);}
    void CaptureBoard(string name){
        using(var b=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(b))Render(g);
            b.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sudoku-"+name+".png"));
        }
    }
    void Tap(int id){
        Rectangle r=Box(id);
        var e=new MouseEventArgs(MouseButtons.Left,1,(int)((r.X+r.Width/2)*Zoom),(int)((r.Y+r.Height/2)*Zoom),0);
        Verify(Hit(e.Location)==id,"hit "+id);
        OnMouseDown(e);OnMouseUp(e);
    }
    void Key(Keys k){
        var msg=new Message();Verify(ProcessCmdKey(ref msg,k),"key "+k);
    }
    public void TestEntry(){
        CaptureBoard("start");
        int first=game.Selected,fixedCell=Array.FindIndex(game.Given,v=>v!=0);
        Tap(fixedCell);Tap(Digit+4);
        Verify(game.Values[fixedCell]==game.Given[fixedCell]&&!game.Started,"given protected");
        int peer=-1,duplicate=-1;
        for(int i=0;i<81;i++){
            if(i==first||!SudokuGame.Related(first,i))continue;
            if(game.Given[i]==0)peer=i;
            else duplicate=i;
        }
        Verify(peer>=0&&duplicate>=0,"test layout");
        int n=game.Solution[first],other=n==9?1:n+1;
        Tap(peer);Tap(Pencil);Key(Keys.NumPad0+n);Tap(Digit+other-1);
        Verify(game.Notes[peer]==((1<<n)|(1<<other))&&clock.IsRunning,"notes");
        CaptureBoard("notes");
        Key(Keys.N);Tap(first);Key(Keys.D0+n);
        Verify(game.Values[first]==n&&game.Notes[peer]==1<<other,"clear used note");
        Key(Keys.Control|Keys.Z);
        Verify(game.Values[first]==0&&(game.Notes[peer]&(1<<n))!=0,"undo restores notes");
        Tap(Digit+game.Given[duplicate]-1);Tap(CheckBoard);
        Verify(game.Conflict(first)&&game.Wrong(first)&&checking,"conflict");
        CaptureBoard("error");Tap(Erase);Verify(game.Values[first]==0,"erase");
        Key(Keys.H);Verify(game.Values[game.Selected]==game.Solution[game.Selected]&&game.Hints==1,"hint");
        CaptureBoard("hint");
        Tap(Undo);Verify(game.Missing==Array.FindAll(game.Given,v=>v==0).Length,"undo hint");
        Tap(New);Verify(pending==0&&!clock.IsRunning,"ask before replacing");
        CaptureBoard("confirm");Key(Keys.Escape);Verify(clock.IsRunning,"cancel");
        Tap(Pause);Verify(Parked&&!failed,"pause and save");CaptureBoard("pause");
        long ms;var restored=SudokuGame.Load(file,out ms);
        Verify(restored.Notes[peer]==game.Notes[peer]&&restored.Selected==game.Selected&&restored.Hints==1&&
            restored.Started&&restored.Level==0&&ms==Millis,"restore notes and elapsed");
        Tap(Accept);
    }
    public void TestSolve(){
        Key(Keys.P);Verify(!paused&&clock.IsRunning,"resume");
        Tap(Easy+1);Tap(Accept);Verify(game.Level==1&&!game.Started,"confirm new level");
        CaptureBoard("standard");Tap(Easy+2);CaptureBoard("challenge");
        for(int k=0;k<3;k++){
            int level=(k+2)%3;
            if(k!=0)Tap(Easy+level);
            Verify(game.Level==level,"difficulty");
            int moves=0;
            if(level==0){
                for(int i=0;i<81&&game.Missing>1;i++)if(game.Values[i]==0){
                    Tap(i);Tap(Digit+game.Solution[i]-1);
                }
                int last=Array.IndexOf(game.Values,0);
                Tap(last);Tap(Digit+game.Solution[last]%9);
                Verify(!celebrate&&checking&&game.Missing==0&&game.Wrong(last),"full but incorrect");
                Key(Keys.D0+game.Solution[last]);
            }else while(!celebrate&&moves++<82)Tap(Hint);
            Verify(celebrate&&game.Complete&&!clock.IsRunning&&game.Missing==0,"complete "+level);
            if(k==0)CaptureBoard("won");
            Tap(Cancel);Verify(!celebrate&&game.Complete,"view solution");
        }
        Key(Keys.F2);Verify(!game.Started&&!game.Complete,"restart");
        Tap(game.Selected);int old=game.Selected;
        bool right=old%9<8;Key(right?Keys.Right:Keys.Left);
        Verify(game.Selected==old+(right?1:-1),"arrows");
        int entry=Array.IndexOf(game.Given,0);Tap(entry);Tap(Digit+game.Solution[entry]-1);
        Tap(Pause);long ms;var copy=SudokuGame.Load(file,out ms);
        Verify(copy.Values[entry]==game.Solution[entry]&&copy.Level==game.Level,"restore entry");
        File.WriteAllBytes(file,new byte[]{0,0,0,0});
        bool rejected=false;
        try{SudokuGame.Load(file,out ms);}catch(InvalidDataException){rejected=true;}
        Verify(rejected,"bad file rejected");
        dirty=true;Save();Verify(!failed,"replace bad file");
    }
}

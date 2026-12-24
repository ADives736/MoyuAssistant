using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Launcher {
    void TestMines(){
        OpenFolder();
        int index=games.FindIndex(a=>a.Name=="扫雷");
        Require(index>=0,"mines registered");
        var r=GameRect(index);
        Run(Hit(new Point((r.Left+42)*Width/W,(r.Top+30)*Height/H)));
        Require(activeGame==mines&&mines.Visible&&!Visible,"mines launch");
        mines.TestRules();
        ToggleDesktop();Require(!mines.Visible,"mines hidden");
        ToggleDesktop();Require(mines.Visible&&mines.HasProgress,"mines revealed");
        mines.Close();Require(folderOpen&&!inGame&&Visible,"return to games");
        RunFolder(GameKey+index);Require(mines.Visible&&mines.HasProgress,"mines resume");
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"mines.log"),
            "PASS 3 levels, first-click protection on 817 positions, counts, flags, flood, chord, loss, win, timer, confirmation, local save and restore, navigation");
    }
}

partial class MinesWindow {
    public bool HasProgress {get{return Playing&&board.Opened>0;}}
    static void Check(bool ok,string name){if(!ok)throw new Exception("mines "+name);}
    void Shot(string name){
        using(var bmp=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(bmp))Render(g);
            bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    void Tap(int id,MouseButtons b=MouseButtons.Left){
        var rect=Rect(id);var e=new MouseEventArgs(b,1,(int)((rect.X+rect.Width/2)*ScaleFactor),(int)((rect.Y+rect.Height/2)*ScaleFactor),0);
        OnMouseDown(e);OnMouseUp(e);
    }
    public void TestRules(){
        var random=new Random(17);
        for(int level=0;level<3;level++){
            for(int i=0;i<MineField.Widths[level]*MineField.Heights[level];i++){
                var m=new MineField(level,random);
                Check(m.Reveal(i)&&m.Open[i]&&m.Number[i]==0&&m.Around(i).All(j=>m.Open[j]),"safe neighborhood");
                Check(m.Mine.Count(x=>x)==m.Total,"mine count");
                for(int j=0;j<m.Mine.Length;j++)
                    Check(m.Number[j]==m.Around(j).Count(k=>m.Mine[k]),"adjacency");
            }
        }
        var flags=new MineField(0,random);flags.Mark(0);
        Check(!flags.Reveal(0)&&!flags.Started,"flag before first click");
        flags.Reveal(1);Check(!flags.Open[0]&&!flags.Mine[0],"flood respects flag");
        foreach(bool correct in new[]{true,false}){
            var m=new MineField(0,new Random(9));m.Reveal(40);
            int target=Enumerable.Range(0,m.Mine.Length).First(i=>m.Open[i]&&m.Number[i]>0&&m.Around(i).Any(j=>!m.Open[j]&&!m.Mine[j]));
            var bombs=m.Around(target).Where(j=>m.Mine[j]).ToList();
            int safe=m.Around(target).First(j=>!m.Mine[j]&&!m.Open[j]);
            Check(!m.Reveal(target),"unmatched flags");
            foreach(int j in bombs)m.Mark(j);
            if(!correct){m.Mark(bombs[0]);m.Mark(safe);}
            Check(m.Reveal(target)&&(correct?m.Hit<0&&m.Open[safe]:m.Hit==bombs[0]),"chord");
        }
        Shot("mines-ready");Tap(40,MouseButtons.Right);Check(board.Flags==1,"place flag");
        Tap(40,MouseButtons.Right);Tap(40);Check(Playing,"first reveal");
        saved=37000;
        int mine=Array.IndexOf(board.Mine,true);
        Tap(mine,MouseButtons.Right);Check(board.Flag[mine],"flag");
        Shot("mines");
        Tap(Pause);Check(paused&&Playing,"paused");
        Tap(Pause);Check(!paused,"resume");
        Save();long ms;long[] records;var copy=MineField.Load(file,random,out ms,out records);
        Check(copy.Open.SequenceEqual(board.Open)&&copy.Flag.SequenceEqual(board.Flag)&&copy.Mine.SequenceEqual(board.Mine)&&ms==37000,"reload");
        Tap(PickLevel+1);Check(pending==1,"confirm level");Tap(Cancel);Check(board.Level==0&&Playing,"cancel");
        Tap(mine,MouseButtons.Right);Tap(mine);Check(board.Hit==mine&&board.Finished&&!board.Mark(3),"loss");
        Shot("mines-loss");
        Tap(Restart);Check(!board.Started&&Millis==0,"restart");
        Tap(40);saved=58000;
        for(int i=0;i<board.Open.Length;i++)if(!board.Mine[i]&&!board.Open[i])Tap(i);
        Check(board.Won&&board.Flags==10&&best[0]==58000,"win and record");
        Shot("mines-win");
        copy=MineField.Load(file,random,out ms,out records);
        Check(copy.Won&&records[0]==58000,"win persisted");
        Tap(PickLevel+1);Tap(112);Check(board.Total==40&&Playing,"medium");
        Tap(PickLevel+2);Tap(Confirm);Tap(240);Check(board.Total==99&&Playing,"hard");
        Shot("mines-hard");
    }
}

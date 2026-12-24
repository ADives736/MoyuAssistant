using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void TestLink(){
        string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"link.log");
        File.WriteAllText(log,"Testing");
        LinkBoardTests.Run();
        OpenFolder();Shot(this,"link-folder");
        int index=games.FindIndex(a=>a.Name=="连连看");
        Require(index>=0,"link icon missing");
        Rectangle box=GameRect(index);
        Run(Hit(new Point((box.X+51)*Width/W,(box.Y+32)*Height/H)));
        Require(link!=null&&link==activeGame&&link.Visible&&!Visible,"link launch");
        link.CheckControls();
        ToggleDesktop();Require(!link.Visible&&link.Suspended,"link hide");
        ToggleDesktop();Require(link.Visible&&link.Suspended,"link reveal");
        link.Close();Require(folderOpen&&Visible&&!inGame,"link close");
        RunFolder(GameKey+index);Require(link.Suspended,"link resume");
        link.CheckClear();
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(log,"PASS paths, shuffle, 3 difficulties, folder, mouse, hint, hide, restore, restart, auto-shuffle, clear and replay");
    }
}
partial class LinkWindow {
    public bool Suspended {get{return paused&&!watch.IsRunning&&board.Remaining==46;}}
    void VerifyLink(bool ok,string text){if(!ok)throw new Exception("Link "+text);}
    void SnapLink(string name){
        using(var image=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(image))Render(g);
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"link-"+name+".png"));
        }
    }
    void ClickLink(int id){
        Rectangle r=Box(id);
        var e=new MouseEventArgs(MouseButtons.Left,1,(int)((r.X+r.Width/2)*Zoom),(int)((r.Y+r.Height/2)*Zoom),0);
        VerifyLink(Hit(e.Location)==id,"hit "+id);
        OnMouseDown(e);OnMouseUp(e);
    }
    public void CheckControls(){
        SnapLink("start");
        ClickLink(0);VerifyLink(selected==0&&watch.IsRunning,"select");
        ClickLink(0);VerifyLink(selected==None,"deselect");
        ClickLink(Hint);VerifyLink(hints==1&&board.Path(hintA,hintB)!=null,"hint");
        int a=hintA,b=hintB;
        SnapLink("hint");ClickLink(a);ClickLink(b);
        VerifyLink(board.Remaining==46&&route!=null,"match");
        SnapLink("route");
        ClickLink(Mix);VerifyLink(board.Remaining==46&&mixes==1&&board.Tiles[a]<0,"shuffle");
        ClickLink(Pause);VerifyLink(Suspended,"pause");SnapLink("pause");
        ClickLink(Pause);VerifyLink(!paused&&watch.IsRunning,"resume");
        ClickLink(Restart);VerifyLink(pending==0&&!watch.IsRunning,"new game");
        ClickLink(Cancel);VerifyLink(board.Remaining==46&&watch.IsRunning,"cancel");
    }
    public void CheckClear(){
        ClickLink(Accept);
        ClickLink(Easy+1);ClickLink(Accept);
        VerifyLink(level==1&&board.Remaining==80,"switch level");SnapLink("standard");
        ClickLink(Easy+2);VerifyLink(level==2&&board.Remaining==108,"hard");SnapLink("hard");
        board=new LinkBoard(4,3,new[]{0,0,-1,-1,1,2,-1,-1,2,1,-1,-1},random);
        ClickLink(0);ClickLink(1);
        int a,b;
        VerifyLink(board.Remaining==4&&notice!=null&&board.FindPair(out a,out b),"auto-shuffle");
        NewGame(0);
        for(int i=0;i<3;i++){
            VerifyLink(level==i,"advance");
            int count=board.Remaining/2;
            for(int n=0;n<count;n++){
                VerifyLink(board.FindPair(out a,out b),"playable");
                ClickLink(a);ClickLink(b);
            }
            linkedAt-=400;TickGame();
            VerifyLink(Won&&Dialog&&!watch.IsRunning,"cleared");
            if(i==0)SnapLink("won");
            if(i<2)ClickLink(Cancel);
        }
        ClickLink(Accept);VerifyLink(board.Remaining==108&&!started,"replay");
    }
}

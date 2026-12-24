using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    bool testMotion;
    int previewIndex;
    static string MotionLog {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"motion.log");}}
    void TestDuration(string name){
        Require(moving,name+" started");
        int frames=0;
        var original=animateFrame;
        animateFrame=delegate(float t){frames++;original(t);};
        var sw=System.Diagnostics.Stopwatch.StartNew();
        while(moving&&sw.ElapsedMilliseconds<1500){
            Application.DoEvents();System.Threading.Thread.Sleep(1);
        }
        File.AppendAllText(MotionLog,name+" "+sw.ElapsedMilliseconds+" ms / "+frames+" timer frames\r\n");
        Require(!moving&&surface==null&&!frameTimer.Enabled&&!preciseTimer&&frames>1,name+" cleanup");
    }
    void Preview(int count){
        if(Environment.GetEnvironmentVariable("MOYU_MOTION_PREVIEW")!="1")return;
        frameTimer.Stop();
        for(int i=0;i<=count;i++){
            animateFrame(i/(float)count);
            Shot(this,"launch"+(previewIndex++).ToString("D3"));
        }
        elapsed.Restart();frameTimer.Start();
    }
    public void TestMotion(){
        File.WriteAllText(MotionLog,"");
        testMotion=true;
        Run(1);Run(1);Preview(13);TestDuration("folder open");
        Require(folderOpen&&Visible,"folder visible");
        RunFolder(FolderBack);Preview(10);TestDuration("folder close");
        Require(!folderOpen,"folder closed");
        Run(2);Preview(13);TestDuration("clock open");
        Require(inClock&&workClock.Visible,"clock visible");
        workClock.Back();Preview(10);TestDuration("clock close");
        Require(!inClock&&!workClock.Visible,"clock closed");
        OpenWood();TestDuration("wood open");
        Require(inWood&&wood.Visible,"wood visible");
        GoDesktop();TestDuration("wood close");
        Require(!inWood&&!wood.Visible,"wood closed");
        Run(HelpKey);TestDuration("help open");Run(HelpKey);TestDuration("help close");
        Run(1);ToggleDesktop();Require(!Visible&&!moving,"hide during folder open");
        ToggleDesktop();Require(Visible&&!moving,"restore launcher");
        Run(1);FinishMotion();
        for(int i=0;i<games.Count;i++){
            RunFolder(GameKey+i);
            var f=(Form)activeGame;
            Require(f!=null&&f.Region!=null,"game reveal clip");
            TestDuration(games[i].Name+" open");
            Require(!Visible&&f.Visible&&f.Region==null,"native game cleanup");
            if(i==0){ToggleDesktop();Require(!f.Visible,"game hide");ToggleDesktop();}
            f.Close();TestDuration(games[i].Name+" close");
            Require(Visible&&folderOpen&&!inGame&&!f.Visible&&f.Region==null,"return folder");
        }
        RunFolder(GameKey);ToggleDesktop();
        Require(inGame&&!activeGame.Visible&&!Visible&&!moving,"hide during game open");
        ToggleDesktop();ReturnToFolder();ToggleDesktop();
        Require(!inGame&&!Visible&&!moving,"hide during game close");
        ToggleDesktop();Run(0);TestDuration("reader open");
        Require(inReader&&reader.Visible&&!Visible&&reader.Region==null,"native reader cleanup");
        reader.Close();TestDuration("reader close");
        Require(!inReader&&Visible&&!reader.Visible&&reader.Region==null,"reader parked");
        Run(0);reader.ToggleHide();Require(!Visible&&!reader.Visible&&!moving,"reader hide on open");
        reader.ToggleHide();GoDesktop();FinishMotion();
        Require(!inReader&&Visible,"reader restored");
        TestMovedLaunch();
        testMotion=false;
        File.AppendAllText(MotionLog,"PASS timing, navigation, interruption and cleanup");
    }
    void TestMovedLaunch(){
        Require(layoutDirectory==null,"moved-launch test uses memory only");
        var origin=games[0];
        Run(1);FinishMotion();
        DragTestHold(DragTestCenter(GameRect(origin.Slot)));
        DragTestMove(new Point(12,330));
        DragTestRelease(DragTestCenter(Cell(11)));FinishMotion();
        Require(!folderOpen&&apps.Contains(origin)&&origin.Slot==11,"extract from games");
        DragTestClick(DragTestCenter(Cell(11)));FinishMotion();
        Require(inGame&&windowSource==IconOrigin(origin,false),"desktop game starts at its icon");
        ((Form)activeGame).Close();FinishMotion();
        Require(Visible&&!folderOpen&&!inGame,"desktop game returns to desktop");
        DragTestHold(DragTestCenter(Cell(2)));
        DragTestRelease(DragTestCenter(Cell(11)));FinishMotion();
        DragTestHold(DragTestCenter(Cell(0)));
        DragTestRelease(DragTestCenter(Cell(11)));FinishMotion();
        Shot(this,"mixed-folders");
        DragTestClick(DragTestCenter(Cell(11)));FinishMotion();
        Require(folderOpen&&games.Count==3&&games[0]==origin,"mixed folder opens");
        Shot(this,"mixed-inside");
        RunFolder(GameKey+1);FinishMotion();
        Require(inClock&&small==Pixels(IconOrigin(games[1],true)),"clock expands from folder");
        GoDesktop();FinishMotion();
        Require(folderOpen&&!inClock,"clock returns to same folder");
        RunFolder(GameKey+2);FinishMotion();
        Require(inReader&&windowSource==IconOrigin(games[2],true),"reader launches inside folder");
        reader.Close();FinishMotion();
        Require(Visible&&folderOpen&&!inReader,"reader returns to same folder");
        DragTestHold(DragTestCenter(GameRect(0)));
        DragTestMove(new Point(12,330));DragTestRelease(DragTestCenter(Cell(1)));FinishMotion();
        Require(!folderOpen&&apps.Find(a=>a.Id=="games").Children.Contains(origin),"direct folder transfer");
        foreach(int slot in new[]{3,4}){
            DragTestHold(DragTestCenter(Cell(slot)));
            DragTestRelease(DragTestCenter(Cell(1)));FinishMotion();
        }
        DragTestClick(DragTestCenter(Cell(1)));FinishMotion();
        Require(folderOpen&&GamePages==2,"more than nine apps paginate");
        RunFolder(Next);
        Require(gamePage==1&&Hit(DragTestPoint(DragTestCenter(GameRect(9))))==GameKey+9,"second page accessible");
        Shot(this,"mixed-page-two");
        RunFolder(FolderBack);FinishMotion();LoadDesktopLayout();
        File.AppendAllText(MotionLog,"PASS moved game, mixed folder, window origins, return, transfer and pagination\r\n");
    }
}

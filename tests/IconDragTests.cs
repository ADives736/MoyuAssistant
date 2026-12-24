using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

partial class Launcher {
    const int DragTestTimerMessage=0x0113;
    const uint DragTestRemoveTimer=0x00980001; // PM_REMOVE | PM_QS_POSTMESSAGE

    [StructLayout(LayoutKind.Sequential)]
    struct DragTestMessage {
        public IntPtr Window;
        public uint Message;
        public UIntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public Point Position;
        public uint Private;
    }

    [DllImport("user32.dll",EntryPoint="PeekMessageW")]
    static extern bool PeekDragTestMessage(out DragTestMessage message,IntPtr window,int first,int last,uint flags);
    [DllImport("user32.dll",EntryPoint="DispatchMessageW")]
    static extern IntPtr DispatchDragTestMessage(ref DragTestMessage message);

    Point DragTestPoint(Point logical){
        return new Point((int)Math.Round(logical.X*Width/(float)W),
            (int)Math.Round(logical.Y*Height/(float)H));
    }
    Point DragTestCenter(Rectangle box){
        return new Point(box.X+box.Width/2,box.Y+box.Height/2);
    }
    MouseEventArgs DragTestMouse(Point logical){
        Point p=DragTestPoint(logical);
        return new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0);
    }
    int DragTestApp(string name){return apps.FindIndex(a=>a.Name==name);}
    int DragTestGame(string name){return games.FindIndex(a=>a.Name==name);}
    int DragTestFolder(string member){
        return apps.FindIndex(a=>a.Children!=null&&a.Children.Exists(x=>x.Name==member));
    }
    int DragTestEmptySlot(){
        for(int i=0;i<Rows*Columns;i++)if(!apps.Exists(a=>a.Slot==i))return i;
        return -1;
    }
    void DragTestClick(Point logical){
        var e=DragTestMouse(logical);OnMouseDown(e);OnMouseUp(e);
    }
    void DragTestHold(Point logical){
        OnMouseDown(DragTestMouse(logical));
        Require(holdTimer.Enabled&&iconDrag==null&&Capture,"press starts hold timer and captures pointer");
        PumpDrag(HoldMs+2000,()=>!holdTimer.Enabled);
        Require(iconDrag!=null&&!holdTimer.Enabled&&Capture,"long press lifts icon and captures pointer");
    }
    void PumpDrag(int milliseconds,Func<bool> finished=null){
        // Run WinForms timer callbacks without mixing desktop input into the synthetic gesture.
        var watch=Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<milliseconds&&(finished==null||!finished())){
            DragTestMessage message;
            if(PeekDragTestMessage(out message,IntPtr.Zero,DragTestTimerMessage,DragTestTimerMessage,DragTestRemoveTimer))
                DispatchDragTestMessage(ref message);
            else Thread.Sleep(1);
        }
    }
    void DragTestMove(Point logical){OnMouseMove(DragTestMouse(logical));}
    void DragTestRelease(Point logical){OnMouseUp(DragTestMouse(logical));}
    void DragTestMoveApp(string name,int targetSlot,string shot){
        DragTestMoveAppTo(name,DragTestCenter(Cell(targetSlot)),shot);
    }
    void DragTestMoveAppTo(string name,Point targetPoint,string shot){
        int index=DragTestApp(name);
        Require(index>=0,"drag source app exists: "+name);
        Rectangle from=Cell(apps[index].Slot);
        int before=apps[index].Slot;
        DragTestHold(DragTestCenter(from));
        DragTestMove(targetPoint);
        if(testMotion){
            Require(slideTimer.Enabled,"icons begin to slide");
            PumpDrag(SlideMs+2000,()=>!slideTimer.Enabled);
            Require(!slideTimer.Enabled,"preview settles");
        }
        Shot(this,shot);
        Require(apps[DragTestApp(name)].Slot==before,"drag preview does not commit before release: "+name);
        DragTestRelease(targetPoint);
    }
    void DragTestRestoreApps(List<App> original,Dictionary<App,List<App>> children){
        apps.Clear();
        for(int i=0;i<original.Count;i++){
            original[i].Slot=i;
            original[i].Children=children.ContainsKey(original[i])?new List<App>(children[original[i]]):null;
            apps.Add(original[i]);
        }
        page=0;folderOpen=false;help=false;pressed=hover=focusIndex=-1;
        Invalidate();
    }
    void DragTestRestoreGames(List<App> original){
        games.Clear();
        for(int i=0;i<original.Count;i++){
            original[i].Slot=i;games.Add(original[i]);
        }
        gamePage=0;folderOpen=false;pressed=hover=focusIndex=-1;
        Invalidate();
    }
    void DragTestAppOrder(){
        for(int i=1;i<apps.Count;i++)
            Require(apps[i-1].Slot<apps[i].Slot,"apps stay sorted by slot");
    }
    void DragTestGameOrder(){
        for(int i=1;i<games.Count;i++)
            Require(games[i-1].Slot<games[i].Slot,"games stay sorted by slot");
    }
    void DragTestHitAndOrigin(string name){
        int listIndex=DragTestApp(name);
        Require(listIndex>=0,"app remains in list: "+name);
        Rectangle cell=Cell(apps[listIndex].Slot);
        Require(Hit(DragTestPoint(DragTestCenter(cell)))==listIndex,"Hit follows app's new slot: "+name);
        Rectangle origin=AppOrigin(apps[listIndex].Open);
        Require(origin==new Rectangle(cell.X+15,cell.Y+3,60,60),"AppOrigin follows app's new slot: "+name);
    }
    public void TestIconDrag(){
        List<App> originalApps=new List<App>(apps),originalGames=new List<App>(games);
        var originalChildren=new Dictionary<App,List<App>>();
        for(int i=0;i<originalApps.Count;i++)
            if(originalApps[i].Children!=null)originalChildren[originalApps[i]]=new List<App>(originalApps[i].Children);
        layoutDirectory=Path.Combine(Path.GetTempPath(),"MoyuGrid-"+Guid.NewGuid().ToString("N"));
        try{
            Require(Visible&&!folderOpen&&!help&&!inReader&&!inGame&&!inClock&&!inMemo&&!inWood,
                "drag starts on desktop");
            Require(apps.Count>=4&&games.Count>=3,"drag grids have required items");
            string folderName="迷你游戏";
            int folderIndex=DragTestApp(folderName);
            Require(folderIndex>=0,"folder app is registered");
            Point folderPoint=DragTestCenter(Cell(apps[folderIndex].Slot));

            DragTestClick(folderPoint);
            Require(folderOpen,"single click opens folder");
            var key=new Message();
            ProcessCmdKey(ref key,Keys.Escape);
            Require(!folderOpen,"Escape closes folder after click");

            folderIndex=DragTestApp(folderName);folderPoint=DragTestCenter(Cell(apps[folderIndex].Slot));
            int folderSlot=apps[folderIndex].Slot;
            DragTestHold(folderPoint);Shot(this,"drag-held");DragTestRelease(folderPoint);
            Require(!folderOpen&&DragTestApp(folderName)>=0&&apps[DragTestApp(folderName)].Slot==folderSlot,
                "long press and release in place does not open or move app");

            Point blank=new Point(350,578);
            OnMouseDown(DragTestMouse(folderPoint));DragTestMove(blank);DragTestMove(folderPoint);DragTestRelease(folderPoint);
            Require(!folderOpen&&apps[DragTestApp(folderName)].Slot==folderSlot,
                "short fast movement cancels pending long press");
            DragTestAppOrder();

            DragTestRestoreApps(originalApps,originalChildren);
            string emptySource=originalApps[originalApps.Count-1].Name;
            DragTestMoveApp(emptySource,14,"drag-empty-slot");
            DragTestAppOrder();
            Require(apps[DragTestApp(emptySource)].Slot==14,"drag app to an empty 4x4 slot");
            DragTestHitAndOrigin(emptySource);
            DragTestRestoreApps(originalApps,originalChildren);
            LoadDesktopLayout();
            Require(apps[DragTestApp(emptySource)].Slot==14&&Hit(DragTestPoint(DragTestCenter(Cell(4))))==-1,
                "reload keeps empty spaces and moved app");
            Shot(this,"drag-saved");
            Rectangle reverseTarget=Cell(0);
            DragTestMoveAppTo(emptySource,new Point(reverseTarget.Left+5,reverseTarget.Top+reverseTarget.Height/2),"drag-reverse");
            Require(apps[0].Name==emptySource&&apps[4].Slot==4&&apps[4]==originalApps[3],
                "reverse insertion stops at the nearest gap");

            DragTestRestoreApps(originalApps,originalChildren);
            string first=originalApps[0].Name,second=originalApps[1].Name,third=originalApps[2].Name;
            testMotion=true;
            Rectangle occupiedTarget=Cell(2);
            DragTestMoveAppTo(first,new Point(occupiedTarget.Left+5,occupiedTarget.Top+occupiedTarget.Height/2),"drag-occupied-slot");
            Require(landingIcon==originalApps[0]&&moving,"drop starts snap animation");
            PumpDrag(2000,()=>!frameTimer.Enabled);
            Require(landingIcon==null&&!moving&&!frameTimer.Enabled,"drop animation finishes");
            testMotion=false;
            DragTestAppOrder();
            Require(apps[DragTestApp(first)].Slot==2&&apps[DragTestApp(second)].Slot==0&&
                apps[DragTestApp(third)].Slot==1,"occupied 0 to 2 insertion shifts original 1 and 2 left");
            Require(apps[0].Name==second&&apps[1].Name==third&&apps[2].Name==first,
                "app list is reordered by slot");
            DragTestHitAndOrigin(first);

            DragTestRestoreApps(originalApps,originalChildren);
            Rectangle source=Cell(apps[0].Slot),target=Cell(6);
            DragTestHold(DragTestCenter(source));DragTestMove(DragTestCenter(target));
            Shot(this,"drag-escape");
            ProcessCmdKey(ref key,Keys.Escape);DragTestRelease(DragTestCenter(target));
            Require(apps[0].Name==originalApps[0].Name&&apps[0].Slot==0,
                "Escape cancels an active icon drag");
            DragTestHold(DragTestCenter(source));DragTestMove(DragTestCenter(target));
            Capture=false;DragTestRelease(DragTestCenter(target));
            Require(iconDrag==null&&apps[0].Slot==0&&!slideTimer.Enabled,"lost capture cancels drag");
            DragTestHold(DragTestCenter(source));DragTestMove(DragTestCenter(target));
            OnDeactivate(EventArgs.Empty);DragTestRelease(DragTestCenter(target));
            Require(iconDrag==null&&!Capture&&apps[0].Slot==0&&!slideTimer.Enabled,"deactivation cancels drag");

            DragTestRestoreApps(originalApps,originalChildren);
            source=Cell(apps[0].Slot);
            Point outside=new Point(-20,-20);
            DragTestHold(DragTestCenter(source));DragTestMove(outside);DragTestRelease(outside);
            Require(apps[0].Name==originalApps[0].Name&&apps[0].Slot==0,
                "release outside desktop cancels icon drag");

            DragTestRestoreApps(originalApps,originalChildren);
            source=Cell(apps[0].Slot);target=Cell(5);
            DragTestHold(DragTestCenter(source));DragTestMove(DragTestCenter(target));
            Shot(this,"drag-hide");ToggleDesktop();
            Require(!Visible,"hide interrupts active icon drag");
            PumpDrag(510);
            ToggleDesktop();DragTestRelease(DragTestCenter(target));
            Require(Visible&&apps[0].Name==originalApps[0].Name&&apps[0].Slot==0,
                "show after hide leaves app layout unchanged");

            DragTestRestoreApps(originalApps,originalChildren);
            folderIndex=DragTestApp(folderName);folderPoint=DragTestCenter(Cell(apps[folderIndex].Slot));
            DragTestClick(folderPoint);
            Require(folderOpen,"open game folder for internal drag");
            string gameFirst=originalGames[0].Name,gameSecond=originalGames[1].Name,gameThird=originalGames[2].Name;
            Point gameFrom=DragTestCenter(GameRect(games[0].Slot)),gameTo=DragTestCenter(GameRect(2));
            DragTestHold(gameFrom);DragTestMove(gameTo);Shot(this,"drag-folder-grid");DragTestRelease(gameTo);
            DragTestGameOrder();
            int moved=DragTestGame(gameFirst);
            Require(moved==2&&games[DragTestGame(gameSecond)].Slot==0&&games[DragTestGame(gameThird)].Slot==1,
                "folder 3x3 occupied drag shifts games left");
            Require(Hit(DragTestPoint(DragTestCenter(GameRect(2))))==GameKey+moved,
                "folder Hit follows reordered game plus GameKey");
            ProcessCmdKey(ref key,Keys.Escape);
            Require(!folderOpen,"folder drag test closes cleanly");
            DragTestRestoreApps(originalApps,originalChildren);DragTestRestoreGames(originalGames);
            LoadDesktopLayout();
            Require(apps[0].Name==originalApps[0].Name&&games[2].Name==gameFirst,"desktop and open-folder layouts reload as one snapshot");
            folderIndex=DragTestApp(folderName);
            DragTestClick(DragTestCenter(Cell(apps[folderIndex].Slot)));
            Require(folderOpen,"click folder at restored position");
            ProcessCmdKey(ref key,Keys.Escape);
            ProcessCmdKey(ref key,Keys.Tab);ProcessCmdKey(ref key,Keys.Tab);ProcessCmdKey(ref key,Keys.Enter);
            Require(folderOpen,"keyboard opens folder in restored layout");
            ProcessCmdKey(ref key,Keys.Escape);
            DragTestRestoreApps(originalApps,originalChildren);
            Rectangle legacyTarget=Cell(0);
            DragTestMoveAppTo(second,new Point(legacyTarget.Left+5,legacyTarget.Top+legacyTarget.Height/2),"drag-legacy-order");
            File.WriteAllText(LayoutPath(apps),"reader\t12\ngames\t12\nclock\t-3\nunknown\t0\nmemo\t999\n");
            string newPath=Path.Combine(layoutDirectory,"layout.txt");
            if(File.Exists(newPath))File.Delete(newPath);
            LoadDesktopLayout();
            DragTestAppOrder();
            Require(apps[0].Name==second&&apps[0].Slot==0&&apps[DragTestApp(first)].Slot==12,
                "invalid or duplicate slots cannot hide registered apps");

            DragTestRestoreApps(originalApps,originalChildren);DragTestRestoreGames(originalGames);
            var ordinary=new List<App>();
            for(int i=0;i<originalApps.Count;i++)if(originalApps[i].Children==null)ordinary.Add(originalApps[i]);
            string one=ordinary[0].Name,two=ordinary[1].Name,three=ordinary[2].Name;
            DragTestMoveAppTo(one,DragTestCenter(Cell(apps[DragTestApp(two)].Slot)),"folder-merge");
            int merged=DragTestFolder(one);
            Require(merged>=0&&apps[merged].Children.Count==2&&apps[merged].Children.Exists(a=>a.Name==two),
                "dropping desktop app on another app creates a two-member folder");
            int mergedSlot=apps[merged].Slot;
            Require(!apps.Exists(a=>a.Name==one)&&!apps.Exists(a=>a.Name==two),
                "merged members leave the desktop grid");
            DragTestClick(DragTestCenter(Cell(mergedSlot)));
            Require(folderOpen&&games.Count==2&&games.Exists(a=>a.Name==one)&&games.Exists(a=>a.Name==two),
                "clicking a newly created folder opens its members");
            ProcessCmdKey(ref key,Keys.Escape);
            DragTestMoveAppTo(three,DragTestCenter(Cell(apps[merged].Slot)),"folder-add");
            merged=DragTestFolder(one);
            Require(merged>=0&&apps[merged].Children.Count==3&&apps[merged].Children.Exists(a=>a.Name==three),
                "dropping a desktop app on a folder adds it");
            LoadDesktopLayout();
            merged=DragTestFolder(one);
            Require(merged>=0&&apps[merged].Children.Count==3&&apps[merged].Children.Exists(a=>a.Name==three),
                "restart reloads folder membership");

            string cancelMember=one;
            DragTestClick(DragTestCenter(Cell(apps[merged].Slot)));
            int cancelIndex=DragTestGame(cancelMember);
            Point cancelFrom=DragTestCenter(GameRect(games[cancelIndex].Slot));
            DragTestHold(cancelFrom);DragTestMove(new Point(12,330));
            Shot(this,"folder-extract-edge");
            Require(!folderOpen&&iconDrag!=null,"dragging a folder member beyond panel edge closes panel and keeps drag active");
            ProcessCmdKey(ref key,Keys.Escape);DragTestRelease(new Point(12,330));
            merged=DragTestFolder(cancelMember);
            Require(merged>=0&&apps[merged].Children.Count==3&&!apps.Exists(a=>a.Name==cancelMember),
                "Escape while dragging out restores the member to its folder");
            Require(folderOpen,"Escape reopens the source folder after cancelling extraction");
            ProcessCmdKey(ref key,Keys.Escape);

            DragTestClick(DragTestCenter(Cell(apps[merged].Slot)));
            cancelIndex=DragTestGame(cancelMember);
            cancelFrom=DragTestCenter(GameRect(games[cancelIndex].Slot));
            DragTestHold(cancelFrom);DragTestMove(new Point(12,330));
            DragTestMove(new Point(-20,-20));DragTestRelease(new Point(-20,-20));
            merged=DragTestFolder(cancelMember);
            Require(merged>=0&&apps[merged].Children.Count==3&&!apps.Exists(a=>a.Name==cancelMember),
                "invalid release while dragging out restores the member to its folder");
            Require(folderOpen,"invalid release reopens the source folder after cancelling extraction");
            ProcessCmdKey(ref key,Keys.Escape);

            int empty=DragTestEmptySlot();
            Require(empty>=0,"created folder leaves an available desktop slot");
            DragTestClick(DragTestCenter(Cell(apps[merged].Slot)));
            int outIndex=DragTestGame(one);
            Point outFrom=DragTestCenter(GameRect(games[outIndex].Slot));
            Point emptyPoint=DragTestCenter(Cell(empty));
            DragTestHold(outFrom);DragTestMove(new Point(12,330));
            Require(!folderOpen&&iconDrag!=null,"folder closes when member drag crosses its edge");
            DragTestMove(emptyPoint);DragTestRelease(emptyPoint);
            Require(apps.Exists(a=>a.Name==one&&a.Slot==empty),"folder member drops into empty desktop slot");
            merged=DragTestFolder(two);
            Require(merged>=0&&apps[merged].Children.Count==2&&!apps[merged].Children.Exists(a=>a.Name==one),
                "empty-slot drop removes member from its folder");

            int external=apps.FindIndex(a=>a.Children==null&&a.Name!=two&&a.Name!=three&&a.Name!=one);
            if(external<0)external=apps.FindIndex(a=>a.Children!=null&&
                !a.Children.Exists(x=>x.Name==one||x.Name==two||x.Name==three));
            Require(external>=0,"desktop has target app for cross-panel merge");
            string externalName=apps[external].Name;
            bool externalIsFolder=apps[external].Children!=null;
            int externalChildren=externalIsFolder?apps[external].Children.Count:0;
            int formerFolderSlot=apps[merged].Slot;
            DragTestClick(DragTestCenter(Cell(formerFolderSlot)));
            outIndex=DragTestGame(two);
            outFrom=DragTestCenter(GameRect(games[outIndex].Slot));
            Point externalPoint=DragTestCenter(Cell(apps[external].Slot));
            DragTestHold(outFrom);DragTestMove(new Point(12,330));
            Require(!folderOpen&&iconDrag!=null,"panel remains closed during cross-panel drop");
            DragTestMove(externalPoint);Shot(this,"folder-extract-merge");DragTestRelease(externalPoint);
            Require(!apps.Exists(a=>a.Children!=null&&a.Children.Exists(x=>x.Name==three)),
                "folder dissolves when its final member is dragged out");
            Require(apps.Exists(a=>a.Name==three&&a.Slot==formerFolderSlot),
                "last remaining member returns to the former folder slot");
            int crossFolder=DragTestFolder(two);
            Require(crossFolder>=0&&apps[crossFolder].Children.Exists(a=>a.Name==two)&&
                (externalIsFolder?apps[crossFolder].Children.Count==externalChildren+1:
                    apps[crossFolder].Children.Count==2&&apps[crossFolder].Children.Exists(a=>a.Name==externalName)),
                "folder member dropped on a desktop app joins or creates a folder");
            LoadDesktopLayout();
            crossFolder=DragTestFolder(two);
            Require(crossFolder>=0&&apps.Exists(a=>a.Name==three&&a.Slot==formerFolderSlot),
                "extraction and dissolution persist together");
            DragTestClick(DragTestCenter(Cell(apps[crossFolder].Slot)));
            DragTestHold(DragTestCenter(GameRect(games[DragTestGame(two)].Slot)));
            DragTestRelease(new Point(12,330));
            Require(!folderOpen&&DragTestApp(two)>=0,"release on wallpaper selects a free desktop slot");
            LoadDesktopLayout();
            var ids=new HashSet<string>();
            foreach(var app in apps){
                if(app.Children==null)Require(ids.Add(app.Id),"unique desktop app");
                else foreach(var child in app.Children)Require(ids.Add(child.Id),"unique folder member");
            }
            Require(ids.Count==ordinary.Count+originalGames.Count,"all registered applications still accessible");
        }finally{
            testMotion=false;FinishMotion();CancelPress();
            DragTestRestoreApps(originalApps,originalChildren);DragTestRestoreGames(originalGames);
            if(Directory.Exists(layoutDirectory)){
                File.Delete(LayoutPath(apps));File.Delete(LayoutPath(games));
                File.Delete(Path.Combine(layoutDirectory,"layout.txt"));
                Directory.Delete(layoutDirectory);
            }
            layoutDirectory=null;
            LoadDesktopLayout();
        }
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"drag.log"),
            "PASS desktop and folder drag, folder creation, merge, cancel, removal, persistence and layout reload");
    }
}

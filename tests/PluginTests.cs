using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;

partial class Launcher {
    static void PluginShot(Form form,string name){
        using(var image=new Bitmap(form.Width,form.Height)){
            form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    // Existing rule tests have partial-class probes. Only that test mode uses
    // their instrumented windows. --test plugins uses the actual release DLLs.
    PinballWindow pinball;
    SpiderWindow spider;
    LandlordWindow landlord;
    MinesWindow mines;
    TideWindow tide;
    LinkWindow link;
    XiangqiWindow xiangqi;
    SudokuWindow sudoku;
    IMiniGame CreateInstrumentedGame(string id){
        switch(id){
            case "pinball":return pinball=new PinballWindow(ReturnToFolder,true);
            case "spider":return spider=new SpiderWindow(ReturnToFolder,true);
            case "landlord":return landlord=new LandlordWindow(ReturnToFolder,true);
            case "mines":return mines=new MinesWindow(ReturnToFolder,true);
            case "tide":return tide=new TideWindow(ReturnToFolder,true);
            case "link":return link=new LinkWindow(ReturnToFolder,true);
            case "xiangqi":return xiangqi=new XiangqiWindow(ReturnToFolder,true);
            case "sudoku":return sudoku=new SudokuWindow(ReturnToFolder,true);
        }
        return null;
    }
    static void ChangeZipEntry(string archive,string name,string content){
        using(var zip=ZipFile.Open(archive,ZipArchiveMode.Update)){
            var existing=zip.GetEntry(name);
            if(existing!=null)existing.Delete();
            using(var writer=new StreamWriter(zip.CreateEntry(name).Open()))writer.Write(content);
        }
    }
    void TestPlugins(){
        var root=AppDomain.CurrentDomain.BaseDirectory;
        string log=Path.Combine(root,"plugins.log");
        File.WriteAllText(log,"");
        Require(packageErrors.Count==0&&plugins.Count==8&&games.Count==8,"all bundled manifests discovered");
        Require(plugins.TrueForAll(p=>p.Window==null),"cold startup");
        Shot(this,"plugins-home");
        using(var panel=new AppManager(this)){
            panel.Opacity=0;panel.Show(this);panel.Update();PluginShot(panel,"plugins-manager");panel.Close();
        }
        foreach(var plugin in plugins){
            Require(!Array.Exists(AppDomain.CurrentDomain.GetAssemblies(),a=>a.GetName().Name==plugin.Item.Id),
                "no game assembly loaded by icon or manager");
        }
        testMotion=true;
        OpenFolder();FinishMotion();
        for(int i=0;i<games.Count;i++){
            var item=games[i];
            RunFolder(GameKey+i);FinishMotion();
            var window=(Form)activeGame;
            Require(window.Visible&&!Visible&&window.GetType().Assembly.GetName().Name==item.Id,"dynamic "+item.Id);
            ToggleDesktop();Require(!window.Visible,"hide plugin");ToggleDesktop();
            window.Close();FinishMotion();
            Require(Visible&&folderOpen&&!inGame,"return "+item.Id);
            RunFolder(GameKey+i);FinishMotion();
            Require(activeGame==window,"reuse "+item.Id);window.Close();FinishMotion();
            File.AppendAllText(log,"PASS "+item.Id+" loaded, hidden, resumed and returned\r\n");
        }
        RunFolder(FolderBack);FinishMotion();
        string temp=Path.Combine(root,"plugins-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var sample=Path.GetFullPath(Path.Combine(root,@"..\..\examples\Stopwatch\Stopwatch.moyu"));
        try{
            appsRoot=Path.Combine(temp,"Apps");layoutDirectory=temp;
            ScanPlugins();
            Require(!apps.Exists(a=>a.Children!=null)&&plugins.Count==0,"no games required by host");
            var package=AppPackages.Inspect(sample);
            InstallPackage(sample,package);
            var first=FindPlugin(package.Id);
            Require(first!=null&&first.Window==null,"install without running");
            Run(apps.IndexOf(first.Item));FinishMotion();
            Require(inGame&&activeGame.Visible,"example opens");
            var stopwatch=(Form)activeGame;
            var start=(Button)FindCaption(stopwatch,"开始");
            start.PerformClick();PumpDrag(125);
            ((Button)FindCaption(stopwatch,"计次")).PerformClick();start.PerformClick();
            Require(start.Text=="继续"&&!FindCaption(stopwatch,"计次").Enabled,"stopwatch starts and pauses");
            PluginShot(stopwatch,"plugins-stopwatch");
            ((Button)FindCaption(stopwatch,"重置")).PerformClick();
            Require(start.Text=="开始","stopwatch resets");
            stopwatch.Close();FinishMotion();
            Require(Visible&&!inGame&&!folderOpen,"example returns");
            var to=DragTestCenter(Cell(13));
            DragTestHold(DragTestCenter(Cell(first.Item.Slot)));DragTestRelease(to);FinishMotion();
            var newer=Path.Combine(temp,"new.moyu");File.Copy(sample,newer);
            ChangeZipEntry(newer,"manifest.json","{\"api\":1,\"id\":\"example.stopwatch\",\"name\":\"秒表\",\"version\":\"2.0\"}");
            InstallPackage(newer,AppPackages.Inspect(newer));
            var second=FindPlugin(package.Id);
            Require(second.Package.Version=="2.0"&&second.Item.Slot==13&&stopwatch.IsDisposed,"upgrade preserves layout");
            Run(apps.IndexOf(second.Item));FinishMotion();((Form)activeGame).Close();FinishMotion();
            ChangeZipEntry(newer,"app.dll","invalid");
            bool rejected=false;
            try{InstallPackage(newer,AppPackages.Inspect(newer));}catch(InvalidDataException){rejected=true;}
            Require(rejected&&AppPackages.Read(second.Package.DirectoryPath).Version=="2.0","invalid update rolled back");
            ChangeZipEntry(newer,"../escape.txt","test");
            rejected=false;
            try{AppPackages.Inspect(newer);}catch(InvalidDataException){rejected=true;}
            Require(rejected&&!File.Exists(Path.Combine(temp,"escape.txt")),"reject unsafe entry");
            RemovePackage(package.Id);
            Require(plugins.Count==0&&!Directory.Exists(second.Package.DirectoryPath),"uninstall");
            Directory.CreateDirectory(Path.Combine(appsRoot,"broken"));
            ScanPlugins();Require(packageErrors.Count==1&&apps.Count==4,"bad directory skipped");
            File.AppendAllText(log,"PASS standalone package, upgrade, invalid update, layout, uninstall, bad package and empty catalog\r\nDONE");
        }finally{
            DisposePlugins();
            Directory.Delete(temp,true);
        }
    }
    static Control FindCaption(Form form,string text){
        foreach(Control control in form.Controls)if(control.Text==text)return control;
        return null;
    }
}

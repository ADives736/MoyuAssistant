using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

partial class Launcher {
    sealed class Plugin {
        public AppPackage Package;
        public App Item;
        public Bitmap Picture;
        public IMiniGame Window;
        public DateTime Built;
    }
    string appsRoot=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Apps");
    readonly List<Plugin> plugins=new List<Plugin>();
    readonly List<string> packageErrors=new List<string>();
    const int MaxPlugins=240;

    Plugin FindPlugin(string id){return plugins.Find(p=>p.Package.Id==id);}
    void CheckPluginId(string id){
        if(Array.Exists(coreApps,a=>a.Id==id))throw new InvalidDataException("应用标识与系统应用冲突。");
        if(plugins.Count>=MaxPlugins&&FindPlugin(id)==null)throw new InvalidDataException("应用数量已达上限。");
    }
    void ScanPlugins(){
        var next=new List<Plugin>();
        packageErrors.Clear();
        string[] paths=new string[0];
        try{if(Directory.Exists(appsRoot))paths=Directory.GetDirectories(appsRoot);}
        catch(Exception ex){packageErrors.Add(ex.Message);if(defaultDesktop!=null)return;}
        foreach(string path in paths){
            string id=Path.GetFileName(path);
            if(id.StartsWith("."))continue;
            try{
                if(next.Count>=MaxPlugins)throw new InvalidDataException("超出插件数量上限。");
                var package=AppPackages.Read(path);
                if(id!=package.Id||Array.Exists(coreApps,a=>a.Id==id))
                    throw new InvalidDataException("目录名与应用标识不符或标识已占用。");
                var plugin=new Plugin{Package=package,Built=File.GetLastWriteTimeUtc(Path.Combine(path,"app.dll"))};
                plugin.Item=new App{Id=id,Name=package.Name,Icon=g=>PaintPlugin(g,plugin),Open=()=>OpenPlugin(plugin)};
                var old=FindPlugin(id);
                if(old!=null&&old.Built==plugin.Built&&old.Package.Version==package.Version){
                    plugin.Window=old.Window;old.Window=null;
                }
                next.Add(plugin);
            }catch(Exception ex){packageErrors.Add(id+" · "+ex.Message);}
        }
        DisposePlugins();
        next.Sort((a,b)=>a.Package.Order!=b.Package.Order?a.Package.Order.CompareTo(b.Package.Order):
            String.CompareOrdinal(a.Package.Id,b.Package.Id));
        plugins.AddRange(next);
        var home=new List<App>(coreApps);
        var group=new List<App>();
        foreach(var p in plugins)(p.Package.Order>0?group:home).Add(p.Item);
        defaultDesktop=home.ToArray();defaultGames=group.ToArray();
        hover=pressed=focusIndex=-1;
        LoadDesktopLayout();Invalidate();
    }
    static void PaintPlugin(Graphics g,Plugin plugin){
        if(plugin.Picture==null){
            var picture=new Bitmap(180,180);
            using(var canvas=Graphics.FromImage(picture)){
                try{
                    string path=Path.Combine(plugin.Package.DirectoryPath,"icon.png");
                    if(!File.Exists(path)||new FileInfo(path).Length>2097152)throw new InvalidDataException();
                    using(var stream=File.OpenRead(path)){
                        var head=new byte[24];
                        if(stream.Read(head,0,head.Length)!=24||BitConverter.ToUInt32(head,0)!=0x474e5089||
                            BitConverter.ToUInt32(head,12)!=0x52444849)throw new InvalidDataException();
                        for(int i=16;i<=20;i+=4)
                            if(head[i]!=0||head[i+1]!=0||head[i+2]>7)throw new InvalidDataException();
                        stream.Position=0;
                        using(var img=Image.FromStream(stream))canvas.DrawImage(img,0,0,180,180);
                    }
                }catch(Exception){Ui.Logo(canvas,0,0,180);}
            }
            plugin.Picture=picture;
        }
        g.DrawImage(plugin.Picture,new Rectangle(0,0,60,60));
    }
    IMiniGame CreatePluginWindow(Plugin plugin){
        var pkg=plugin.Package;
#if TEST
        if(testing&&testUrl!="plugins"){
            var local=CreateInstrumentedGame(pkg.Id);
            if(local!=null)return local;
        }
#endif
        // Read bytes on first launch so a plugin can be replaced without locking its files.
        var assembly=Assembly.Load(File.ReadAllBytes(Path.Combine(pkg.DirectoryPath,"app.dll")));
        var type=assembly.GetType("MoyuPlugin",true);
        if(!typeof(IMoyuApp).IsAssignableFrom(type))throw new InvalidDataException("应用未实现当前版本的插件接口。");
        var factory=(IMoyuApp)Activator.CreateInstance(type);
        string dataRoot=testing?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):Path.GetDirectoryName(wallpaperFile);
        string data=Path.Combine(dataRoot,"AppData",pkg.Id);
        Directory.CreateDirectory(data);
        IMiniGame window=null;
        window=factory.Create(delegate{if(!quitting&&window!=null&&activeGame==window)ReturnToFolder();},
            testing,pkg.DirectoryPath,data);
        var form=window as Form;
        if(form==null||form.IsDisposed)throw new InvalidDataException("应用未提供可用窗口。");
        form.FormClosed+=delegate{
            if(!quitting&&activeGame==window){
                activeGame=null;FinishMotion();ShowHome(launchedInFolder);
            }
        };
        return window;
    }
    void OpenPlugin(Plugin plugin){
        try{
            if(plugin.Window==null||((Form)plugin.Window).IsDisposed)plugin.Window=CreatePluginWindow(plugin);
            launchedInFolder=folderOpen;
            activeGame=plugin.Window;pressed=hover=focusIndex=-1;
            tray.Text=plugin.Item.Name+" · 双击恢复";
            LaunchWindow((Form)activeGame,IconOrigin(plugin.Item,folderOpen),activeGame.Reveal);
        }catch(Exception ex){
            activeGame=null;
            ReleaseWindow(plugin);
            ShowHome(folderOpen);
            if(testing)throw;
            MessageBox.Show(this,ex.GetBaseException().Message,"无法打开「"+plugin.Item.Name+"」",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }
    static void ReleaseWindow(Plugin plugin){
        if(plugin==null||plugin.Window==null)return;
        try{((Form)plugin.Window).Dispose();}catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex);}
        plugin.Window=null;
    }
    void DisposePlugins(){
        foreach(var p in plugins){
            ReleaseWindow(p);
            if(p.Picture!=null)p.Picture.Dispose();
        }
        plugins.Clear();
    }
}

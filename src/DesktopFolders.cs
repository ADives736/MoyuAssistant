using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    readonly App[] coreApps;
    App[] defaultDesktop,defaultGames;

    App NewFolder(string id){
        var folder=new App{Id=id,Name=id=="games"?"迷你游戏":"文件夹 "+id.Substring(6),Children=new List<App>()};
        folder.Open=delegate{SelectFolder(folder);OpenFolder();};
        folder.Icon=g=>DrawFolderPreview(g,folder);
        return folder;
    }
    void SelectFolder(App folder){
        if(currentFolder!=folder)gamePage=0;
        currentFolder=folder;
        games=folder==null?new List<App>():folder.Children;
        gamePage=Math.Min(gamePage,GamePages-1);
    }
    static void SortIcons(List<App> items){
        items.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
        CompactPages(items,Rows*Columns);
    }
    static void CompactPages(List<App> items,int count){
        int previous=-1,next=-1;
        foreach(var item in items){
            int original=item.Slot/count;
            if(original!=previous){previous=original;next++;}
            item.Slot=next*count+item.Slot%count;
        }
    }
    void LoadDesktopLayout(){
        // The registry owns the launch actions. The file only records icon identities and positions.
        var registry=new Dictionary<string,App>();
        foreach(var item in defaultDesktop)if(item.Children==null)registry.Add(item.Id,item);
        foreach(var item in defaultGames)registry.Add(item.Id,item);
        var records=layoutDirectory==null?null:IconLayoutStore.LoadLayout(Path.Combine(layoutDirectory,"layout.txt"),
            new List<string>(registry.Keys).ToArray());
        apps.Clear();page=gamePage=0;folderOpen=launchedInFolder=false;
        if(records==null){
            // Import the two original grids until the first change is saved in the unified format.
            var folder=NewFolder("games");
            foreach(var item in defaultDesktop)apps.Add(item.Children==null?item:folder);
            folder.Children.AddRange(defaultGames);
            SelectFolder(folder);
            LoadIcons(apps,((apps.Count+15)/16)*16);
            LoadIcons(games,Math.Max(PerPage,((games.Count+PerPage-1)/PerPage)*PerPage));
            NormalizeFolder(folder);
            SortIcons(apps);
            return;
        }
        foreach(var record in records){
            if(record.Parent.Length!=0)continue;
            App item;
            if(!registry.TryGetValue(record.Id,out item)){
                item=NewFolder(record.Id);
                registry.Add(item.Id,item);
            }
            item.Slot=record.Slot;apps.Add(item);
        }
        foreach(var record in records){
            if(record.Parent.Length==0)continue;
            var child=registry[record.Id];
            child.Slot=record.Slot;
            registry[record.Parent].Children.Add(child);
        }
        foreach(var folder in apps.FindAll(a=>a.Children!=null))NormalizeFolder(folder);
        SortIcons(apps);
        SelectFolder(apps.Find(a=>a.Id=="games")??apps.Find(a=>a.Children!=null));
    }
    void SaveDesktopLayout(){
        if(layoutDirectory==null)return;
        var records=new List<IconPlacement>();
        foreach(var item in apps){
            records.Add(new IconPlacement{Id=item.Id,Parent="",Slot=item.Slot});
            if(item.Children!=null)foreach(var child in item.Children)
                records.Add(new IconPlacement{Id=child.Id,Parent=item.Id,Slot=child.Slot});
        }
        if(!IconLayoutStore.SaveLayout(Path.Combine(layoutDirectory,"layout.txt"),records))
            tray.ShowBalloonTip(2500,"摸鱼助手","这次图标位置未能保存，重启后会恢复原布局。",ToolTipIcon.Info);
    }
    void NormalizeFolder(App folder){
        var children=folder.Children;
        if(children.Count<=1){
            apps.Remove(folder);
            if(children.Count==1){
                children[0].Slot=folder.Slot;apps.Add(children[0]);
                children.Clear();
            }
            if(currentFolder==folder)SelectFolder(null);
            return;
        }
        children.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
        // A user may have emptied the first page by dragging out all of its apps.
        CompactPages(children,PerPage);
        if(currentFolder==folder)gamePage=Math.Min(gamePage,GamePages-1);
    }
    App GroupIcons(App item,App target){
        if(target.Children==null){
            int n=1;
            while(apps.Exists(a=>a.Id=="folder"+n))n++;
            var folder=NewFolder("folder"+n);
            folder.Slot=target.Slot;
            apps.Remove(target);apps.Add(folder);
            target.Slot=0;folder.Children.Add(target);
            target=folder;
        }
        int free=0;
        while(target.Children.Exists(a=>a.Slot==free))free++;
        item.Slot=free;target.Children.Add(item);target.Children.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
        return target;
    }
    static void DrawFolderPreview(Graphics g,App folder){
        Pill(g,Color.FromArgb(216,248,253,255),new Rectangle(0,0,60,60),15);
        using(var edge=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var pen=new Pen(Color.FromArgb(190,255,255,255),1.1f))g.DrawPath(pen,edge);
        bool compact=folder.Children.Count>4;
        int columns=compact?3:2,size=compact?14:21,step=compact?17:25;
        for(int i=0;i<Math.Min(9,folder.Children.Count);i++){
            var state=g.Save();
            int inset=compact?6:7;
            g.TranslateTransform(inset+i%columns*step,inset+i/columns*step);
            g.ScaleTransform(size/60f,size/60f);
            folder.Children[i].Icon(g);
            g.Restore(state);
        }
    }
}

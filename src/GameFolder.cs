using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Launcher {
    List<App> games=new List<App>();
    App currentFolder;
    bool launchedInFolder;
    IMiniGame activeGame;
    bool inGame {get{return activeGame!=null;}}
    bool folderOpen;
    int gamePage;
    const int FolderBack=2000,GameKey=2100,PerPage=9;
    int GamePages {get{return games.Count==0?1:games[games.Count-1].Slot/PerPage+1;}}

    void OpenFolder(){
        if(currentFolder!=null)PresentPanel(PanelKind.Folder,true);
    }
    void ParkGame(){
        if(!inGame)return;
        activeGame.Conceal();activeGame=null;
    }
    void ReturnToFolder(){
        ReturnHome(launchedInFolder);
    }
    static Rectangle GameRect(int i){
        i%=PerPage;
        return new Rectangle(42+i%3*102,207+i/3*104,102,94);
    }
    int FolderHit(int x,int y){
        if(!new Rectangle(26,143,338,416).Contains(x,y)||x>=308&&y<202)return FolderBack;
        for(int i=0;i<games.Count;i++){
            if(games[i].Slot/PerPage==gamePage&&GameRect(games[i].Slot).Contains(x,y))return GameKey+i;
        }
        if(GamePages>1&&y>=519)return x<195?Prev:Next;
        return -1;
    }
    void RunFolder(int id){
        if(id==FolderBack){PresentPanel(PanelKind.Folder,false);return;}
        if(id==Prev||id==Next){gamePage=Math.Max(0,Math.Min(GamePages-1,gamePage+(id==Next?1:-1)));focusIndex=-1;}
        if(id>=GameKey&&id-GameKey<games.Count)games[id-GameKey].Open();
        Invalidate();
    }
    bool FolderKeys(Keys k){
        if(k==Keys.Escape){RunFolder(FolderBack);return true;}
        int first=games.FindIndex(a=>a.Slot/PerPage==gamePage);
        if(k==Keys.Enter||k==Keys.Space){RunFolder(focusIndex>=GameKey?focusIndex:GameKey+first);return true;}
        int step=k==Keys.Right||k==Keys.Tab?1:k==Keys.Left||k==(Keys.Shift|Keys.Tab)?-1:k==Keys.Up?-3:k==Keys.Down?3:0;
        if(step==0)return false;
        int n=focusIndex<GameKey?first:(focusIndex-GameKey+games.Count*3+step)%games.Count;
        focusIndex=GameKey+n;gamePage=games[n].Slot/PerPage;Invalidate();return true;
    }
    void DrawFolder(Graphics g){
        Pill(g,Color.FromArgb(240,250,255),new Rectangle(26,143,338,416),30);
        LabelAt(g,currentFolder.Name,Navy,19,195,176,"Microsoft YaHei UI",true);
        Highlight(g,FolderBack,new Rectangle(311,157,36,36),17);
        using(var p=new Pen(Navy,1.7f)){g.DrawLine(p,324,170,334,180);g.DrawLine(p,324,180,334,170);}
        DrawIcons(g,true);
        if(iconDrag!=null)LabelAt(g,"拖出文件夹边缘，移到桌面",Ui.Green,13,195,534);
        else if(GamePages>1)LabelAt(g,"‹     "+(gamePage+1)+" / "+GamePages+"     ›",Navy,15,195,536);
    }
}

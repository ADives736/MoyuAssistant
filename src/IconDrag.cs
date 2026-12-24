using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    const int HoldMs=400,SlideMs=145;
    readonly Timer holdTimer=new Timer{Interval=HoldMs};
    readonly Timer slideTimer=new Timer{Interval=15};
    IconDrag iconDrag;
    string layoutDirectory;
    App landingIcon;
    Rectangle landingBounds;

    // Keep the real order intact during the gesture. Every preview is calculated
    // from the original slots, even when the pointer reverses direction.
    sealed class IconDrag {
        public App Item,SourceFolder,Merge;
        public Rectangle Start;
        public List<App> Items;
        public int Index,Target;
        public Point Pointer;
        public int[] Preview;
        public Rectangle[] From;
        public bool Animate;
        public readonly Stopwatch Slide=new Stopwatch();
    }

    string LayoutPath(List<App> items){
        return Path.Combine(layoutDirectory,items==games?"game-layout.txt":"desktop-layout.txt");
    }
    void LoadIcons(List<App> items,int capacity){
        int[] slots=layoutDirectory==null?null:IconLayoutStore.Load(LayoutPath(items),items.ConvertAll(a=>a.Id).ToArray(),capacity);
        for(int i=0;i<items.Count;i++)items[i].Slot=slots==null?i:slots[i];
        items.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
    }
    bool IsIcon(int id){
        return folderOpen?id>=GameKey&&id<GameKey+games.Count:id>=0&&id<apps.Count;
    }
    Point LogicalPoint(Point p){
        return new Point(p.X*W/Width,p.Y*H/Height);
    }
    bool BeyondSlop(Point location){
        double dx=(location.X-offset.X)*W/(double)Width,dy=(location.Y-offset.Y)*H/(double)Height;
        return dx*dx+dy*dy>9*9;
    }
    void LiftIcon(){
        holdTimer.Stop();
        if(!Capture||!IsIcon(pressed)||moving||!Visible){CancelPress();return;}
        var items=folderOpen?games:apps;
        int index=folderOpen?pressed-GameKey:pressed;
        iconDrag=new IconDrag{
            Item=items[index],SourceFolder=folderOpen?currentFolder:null,Start=IconOrigin(items[index],folderOpen),
            Items=items,Index=index,Target=items[index].Slot,Pointer=LogicalPoint(offset),
            Preview=items.ConvertAll(a=>a.Slot).ToArray(),From=new Rectangle[items.Count],Animate=CanAnimate
        };
        pressed=hover=-1;
        Cursor=Cursors.SizeAll;Invalidate();
    }
    void CancelPress(){
        holdTimer.Stop();slideTimer.Stop();
        if(iconDrag!=null&&iconDrag.SourceFolder!=null)folderOpen=true;
        iconDrag=null;pressed=hover=-1;dragging=false;
        if(Capture)Capture=false;
        Cursor=Cursors.Default;Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture&&(dragging||pressed>=0||iconDrag!=null))CancelPress();
    }
    protected override void OnDeactivate(EventArgs e){
        if(dragging||pressed>=0||iconDrag!=null)CancelPress();
        base.OnDeactivate(e);
    }
    Rectangle GridBox(bool folder,int slot){return folder?GameRect(slot):Cell(slot);}
    int DropSlot(Point pointer){
        int count=folderOpen?PerPage:Rows*Columns;
        int first=(folderOpen?gamePage:page)*count;
        for(int i=first;i<first+count;i++){
            var box=GridBox(folderOpen,i);
            // Include the spacing between rows so there are no dead strips.
            box.Inflate(0,folderOpen?5:2);
            if(box.Contains(pointer))return i;
        }
        return -1;
    }
    Rectangle PreviewBox(int index){
        var d=iconDrag;
        var end=GridBox(folderOpen,d.Preview[index]);
        if(!d.Slide.IsRunning||d.Slide.ElapsedMilliseconds>=SlideMs)return end;
        return Blend(d.From[index],end,Ease((float)d.Slide.ElapsedMilliseconds/SlideMs));
    }
    void ExitDraggedFolder(IconDrag d){
        // Keep membership untouched until release. Escape can reopen the original page.
        folderOpen=false;
        slideTimer.Stop();d.Slide.Reset();
        d.Items=apps;d.Index=-1;d.Target=-1;
        d.Preview=apps.ConvertAll(a=>a.Slot).ToArray();
        d.From=new Rectangle[apps.Count];
    }
    int NearestGap(int target){
        int first=page*Rows*Columns,last=first+Rows*Columns;
        for(int distance=0;distance<Rows*Columns;distance++){
            int right=target+distance,left=target-distance;
            if(right<last&&!apps.Exists(a=>a.Slot==right))return right;
            if(left>=first&&!apps.Exists(a=>a.Slot==left))return left;
        }
        return -1;
    }
    int WallpaperGap(Point p){
        // The folder covers most of the grid. Dropping on the narrow band of
        // wallpaper around it should also let the user take an app out.
        if(!new Rectangle(0,50,W,554).Contains(p))return -1;
        int result=-1,best=int.MaxValue;
        for(int i=page*Rows*Columns;i<(page+1)*Rows*Columns;i++){
            if(apps.Exists(a=>a.Slot==i))continue;
            var box=Cell(i);
            int dx=box.X+45-p.X,dy=box.Y+33-p.Y;
            int distance=dx*dx+dy*dy;
            if(distance<best){best=distance;result=i;}
        }
        return result;
    }
    void MoveIcon(Point location){
        var d=iconDrag;
        d.Pointer=LogicalPoint(location);
        if(folderOpen&&!new Rectangle(26,143,338,416).Contains(d.Pointer))ExitDraggedFolder(d);
        int target=d.Index>=0&&!BeyondSlop(location)?d.Item.Slot:DropSlot(d.Pointer);
        if(target<0&&d.Index<0&&ClientRectangle.Contains(location))target=WallpaperGap(d.Pointer);
        App merge=null;
        if(!folderOpen&&target>=0&&d.Item.Children==null){
            var box=Cell(target);
            // The middle of an icon groups apps. Its edges and caption still reorder.
            if(new Rectangle(box.X+20,box.Y+8,50,50).Contains(d.Pointer))
                merge=apps.Find(a=>a.Slot==target&&a!=d.Item);
        }
        int source=d.Index>=0?d.Item.Slot:target<0?-1:NearestGap(target);
        if(source<0&&merge==null)target=-1;
        if(target!=d.Target||merge!=d.Merge){
            for(int i=0;i<d.Items.Count;i++)d.From[i]=PreviewBox(i);
            d.Target=target;d.Merge=merge;
            for(int i=0;i<d.Items.Count;i++)d.Preview[i]=d.Items[i].Slot;
            if(merge==null&&target>=0&&target!=source){
                // Move only the contiguous run up to the first gap or the source.
                int step=Math.Sign(source-target);
                for(int slot=target;slot!=source;slot+=step){
                    int occupant=d.Items.FindIndex(a=>a.Slot==slot);
                    if(occupant<0)break;
                    d.Preview[occupant]=slot+step;
                }
                if(d.Index>=0)d.Preview[d.Index]=target;
            }
            if(d.Animate){d.Slide.Restart();slideTimer.Start();}
        }
        Cursor=target<0?Cursors.No:Cursors.SizeAll;Invalidate();
    }
    void DropIcon(Point location){
        MoveIcon(location);
        var d=iconDrag;
        if(d.Target<0||d.Merge!=null&&d.Merge==d.SourceFolder){CancelPress();return;}
        var item=d.Item;
        var from=HeldBounds();
        bool extracted=d.Index<0;
        bool changed=extracted||d.Target!=item.Slot;
        App destination=item;
        if(extracted)d.SourceFolder.Children.Remove(item);
        if(d.Merge!=null){
            apps.Remove(item);
            destination=GroupIcons(item,d.Merge);
        }else if(changed){
            for(int i=0;i<d.Items.Count;i++)d.Items[i].Slot=d.Preview[i];
            if(extracted){item.Slot=d.Target;apps.Add(item);}
        }
        if(changed){
            if(extracted)NormalizeFolder(d.SourceFolder);
            if(folderOpen)NormalizeFolder(currentFolder);
            else{SortIcons(d.Items);page=Math.Min(page,Pages-1);}
        }
        iconDrag=null;
        CancelPress();
        hover=Hit(location);Cursor=hover>=0?Cursors.Hand:Cursors.Default;
        if(d.Animate){
            var end=IconOrigin(destination,folderOpen);
            if(d.Merge!=null)end.Inflate(-22,-22);
            landingIcon=item;
            Animate(130,delegate(float t){
                landingBounds=Blend(from,end,Ease(t));Invalidate();
            },delegate{landingIcon=null;Invalidate();});
        }
        if(changed)SaveDesktopLayout();
    }
    void DrawIcons(Graphics g,bool folder){
        var items=folder?games:apps;
        int count=folder?PerPage:Rows*Columns;
        int current=folder?gamePage:page;
        bool arranging=iconDrag!=null&&iconDrag.Items==items;
        if(arranging)DrawDropGrid(g,folder,current*count,count);
        for(int i=0;i<items.Count;i++){
            var app=items[i];
            if(app.Slot/count!=current||app==landingIcon||arranging&&i==iconDrag.Index)continue;
            var rect=arranging?PreviewBox(i):GridBox(folder,app.Slot);
            int key=folder?GameKey+i:i;
            if(!arranging)Highlight(g,key,rect,folder?14:17);
            int x=rect.X+rect.Width/2,y=rect.Y+(folder?82:78);
            var state=g.Save();
            g.TranslateTransform(x-30,rect.Y+(folder?5:3)+(pressed==key?2:0));
            if(!folder)IconShadow(g,5,3);
            app.Icon(g);g.Restore(state);
            string caption=app.Name;
            if(caption.Length>6){
                int take=Char.IsHighSurrogate(caption[4])?4:5;
                caption=caption.Substring(0,take)+"…";
            }
            if(folder){LabelAt(g,caption,Navy,14,x,y);continue;}
            Color label=theme==2||rect.Y>=360?Color.White:Navy;
            if(rect.Y>=282){
                if(rect.Y<360)y-=3;
                var backing=label==Color.White?Color.FromArgb(140,Navy):Color.FromArgb(152,255,255,255);
                int width=caption.Length>5?84:68;
                Pill(g,backing,new Rectangle(x-width/2,y-10,width,20),10);
            }
            if(label==Color.White)LabelAt(g,caption,Color.FromArgb(150,Navy),13,x,y+1);
            LabelAt(g,caption,label,13,x,y);
        }
    }
    static void IconShadow(Graphics g,int depth,int shift){
        for(int j=depth;j>0;j--)Pill(g,Color.FromArgb(7,15,53,86),new Rectangle(-j,shift-j,60+2*j,60+2*j),15+j);
    }
    void DrawDropGrid(Graphics g,bool folder,int first,int count){
        for(int i=first;i<first+count;i++){
            var cell=GridBox(folder,i);
            int x=cell.X+cell.Width/2,y=cell.Y+(folder?35:33);
            if(i==iconDrag.Target){
                var rect=new Rectangle(x-38,y-39,76,74);
                bool group=iconDrag.Merge!=null;
                Pill(g,group?Color.FromArgb(210,211,255,238):Color.FromArgb(115,255,255,255),rect,20);
                using(var path=Ui.Round(rect,20))
                using(var p=new Pen(Ui.Green,group?3:2))g.DrawPath(p,path);
            }else if(Array.IndexOf(iconDrag.Preview,i)<0){
                bool light=folder||theme!=2&&cell.Y<360;
                Pill(g,Color.FromArgb(light?55:105,light?Ui.Green:Color.White),new Rectangle(x-4,y-4,8,8),4);
            }
        }
        if(!folder&&Pages==1){
            var d=iconDrag;
            string hint=d.Target<0?"松开取消移动":"松开放置   ·   Esc 取消";
            if(d.Merge!=null)hint=d.Merge==d.SourceFolder?"放回原文件夹":
                d.Merge.Children==null?"松开新建文件夹":"松开加入「"+d.Merge.Name+"」";
            else if(d.Index<0&&d.Target>=0)hint="松开移到桌面";
            Pill(g,d.Merge==null?Color.FromArgb(170,Navy):Ui.Green,new Rectangle(94,570,202,26),13);
            LabelAt(g,hint,Color.White,13,195,583);
        }
    }
    Rectangle HeldBounds(){
        var d=iconDrag;
        if(d.Merge!=null){
            var target=Cell(d.Target);
            return new Rectangle(target.X+39,target.Y-5,46,46);
        }
        var start=LogicalPoint(offset);
        return new Rectangle(d.Start.X+d.Pointer.X-start.X-4,d.Start.Y+d.Pointer.Y-start.Y-11,68,68);
    }
    void DrawHeldIcon(Graphics g){
        var app=landingIcon??iconDrag.Item;
        var rect=landingIcon!=null?landingBounds:HeldBounds();
        var state=g.Save();
        g.TranslateTransform(rect.X,rect.Y);g.ScaleTransform(rect.Width/60f,rect.Height/60f);
        int lift=Math.Max(0,rect.Width-60);
        IconShadow(g,(folderOpen?0:5)+lift,3+lift/2);app.Icon(g);g.Restore(state);
    }
}

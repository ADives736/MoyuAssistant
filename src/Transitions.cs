using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Launcher {
    enum PanelKind {Folder,Clock,Memo,Wood,Help}
    static bool FullPanel(PanelKind kind){return kind==PanelKind.Clock||kind==PanelKind.Memo||kind==PanelKind.Wood;}
    readonly Timer frameTimer=new Timer{Interval=10};
    readonly Stopwatch elapsed=new Stopwatch();
    Action<float> animateFrame;
    Action afterMotion;
    int duration;
    bool moving {get{return animateFrame!=null;}}
    bool behind;
    Bitmap surface,background;
    Rectangle small,large,windowSource;
    PanelKind panelKind;
    float expansion;
    bool returning;
    bool preciseTimer;
    [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint ms);
    [DllImport("user32.dll")]
    static extern bool SystemParametersInfo(uint action,uint param,out int result,uint flags);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window,IntPtr insertAfter,int x,int y,int w,int h,uint flags);
    protected override bool ShowWithoutActivation {get{return behind;}}
    bool CanAnimate {
        get{
#if TEST
            if(testing)return testMotion;
#endif
            int enabled;
            return !quitting&&(!SystemParametersInfo(0x1042,0,out enabled,0)||enabled!=0);
        }
    }
    static float Ease(float t){
        // Short acceleration, then a longer, gentle landing.
        float k=1-t;
        return 1-k*k*k*(1+2.25f*t);
    }
    static Rectangle Blend(Rectangle a,Rectangle b,float t){
        return new Rectangle((int)Math.Round(a.X+(b.X-a.X)*t),(int)Math.Round(a.Y+(b.Y-a.Y)*t),
            (int)Math.Round(a.Width+(b.Width-a.Width)*t),(int)Math.Round(a.Height+(b.Height-a.Height)*t));
    }
    void Animate(int length,Action<float> draw,Action done){
        duration=length;animateFrame=draw;afterMotion=done;
        draw(0);
        if(!moving)return;
        // Request finer scheduling only for the lifetime of this short animation.
        preciseTimer=timeBeginPeriod(1)==0;
        elapsed.Restart();frameTimer.Start();
    }
    void AdvanceMotion(){
        if(!moving)return;
        float t=(float)elapsed.Elapsed.TotalMilliseconds/duration;
        if(t>=1){FinishMotion();return;}
        animateFrame(t);
    }
    void FinishMotion(){
        if(!moving)return;
        StopFrames();
        var done=afterMotion;animateFrame=null;afterMotion=null;
        done();
    }
    void FreeLayers(){
        if(surface!=null){surface.Dispose();surface=null;}
        if(background!=null){background.Dispose();background=null;}
    }
    void StopFrames(){
        frameTimer.Stop();elapsed.Stop();
        if(preciseTimer){timeEndPeriod(1);preciseTimer=false;}
    }
    void StopTransitions(){
        StopFrames();frameTimer.Dispose();
        afterMotion=null;animateFrame=null;FreeLayers();
    }
    Rectangle AppOrigin(Action open){
        if(launchedInFolder){
            var child=games.Find(a=>a.Open==open);
            if(child!=null)return IconOrigin(child,true);
        }
        var app=apps.Find(a=>a.Open==open||a.Children!=null&&a.Children.Exists(c=>c.Open==open));
        return IconOrigin(app,false);
    }
    Rectangle IconOrigin(App app,bool folder){
        var box=GridBox(folder,app==null?0:app.Slot);
        return new Rectangle(box.X+box.Width/2-30,box.Y+(folder?5:3),60,60);
    }
    Rectangle Pixels(Rectangle logical){
        return new Rectangle((int)Math.Round(logical.X*Width/(float)W),(int)Math.Round(logical.Y*Height/(float)H),
            (int)Math.Round(logical.Width*Width/(float)W),(int)Math.Round(logical.Height*Height/(float)H));
    }
    void PresentPanel(PanelKind kind,bool opening){
        FinishMotion();
        hover=pressed=focusIndex=-1;dragging=false;Cursor=Cursors.Default;
        bool play=Visible&&WindowState==FormWindowState.Normal&&CanAnimate;
        bool full=FullPanel(kind);
        if(kind==PanelKind.Clock&&!opening)LeaveClock();
        if(kind==PanelKind.Memo&&!opening)LeaveMemo();
        if(kind==PanelKind.Wood&&!opening)LeaveWood();
        if(full&&opening)launchedInFolder=folderOpen;
        folderOpen=full&&launchedInFolder;help=false;
        Action complete=delegate{
            FreeLayers();
            if(full){
                if(opening){
                    inClock=kind==PanelKind.Clock;inMemo=kind==PanelKind.Memo;inWood=kind==PanelKind.Wood;
                    Control control=inWood?(Control)wood:inClock?(Control)workClock:memo;
                    control.Show();control.BringToFront();
                    if(inMemo)memo.FocusList();else control.Focus();
                    string title=inWood?"电子木鱼":inClock?"摸鱼时钟":"备忘录";
                    Text=title+"   ·   摸鱼助手";tray.Text=title+" · 双击恢复窗口";
                }else{
                    tray.Text="摸鱼助手 · 双击显示桌面";Focus();
                }
            }else if(kind==PanelKind.Folder)folderOpen=opening;
            else help=opening;
            Invalidate();
        };
        if(!play){complete();return;}
        panelKind=kind;
        Rectangle bounds;
        if(full){
            Action open=kind==PanelKind.Wood?(Action)OpenWood:kind==PanelKind.Clock?(Action)OpenClock:OpenMemo;
            small=Pixels(AppOrigin(open));bounds=new Rectangle(0,0,W,H);
        }else if(kind==PanelKind.Folder){
            small=Pixels(IconOrigin(currentFolder,false));bounds=new Rectangle(26,143,338,416);
        }else{
            small=Pixels(new Rectangle(172,608,46,46));bounds=new Rectangle(23,147,344,407);
        }
        large=Pixels(bounds);
        // Render the two live UI layers once. No desktop capture or files.
        background=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(background))PaintHome(g);
        surface=new Bitmap(large.Width,large.Height,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(surface)){
            if(kind==PanelKind.Clock){g.Clear(workClock.BackColor);workClock.PaintClock(g);}
            else if(kind==PanelKind.Memo)memo.PaintPreview(g);
            else if(kind==PanelKind.Wood)wood.PaintWood(g);
            else{
                g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(large.Width/(float)bounds.Width,large.Height/(float)bounds.Height);
                g.TranslateTransform(-bounds.X,-bounds.Y);
                if(kind==PanelKind.Folder)DrawFolder(g);else DrawHelp(g);
            }
        }
        Animate(opening?265:200,delegate(float t){
            expansion=opening?Ease(t):Ease(1-t);Invalidate();
        },complete);
    }
    void PaintTransition(Graphics g){
        float u=expansion;
        g.DrawImageUnscaled(background,0,0);
        int alpha=panelKind==PanelKind.Help?120:panelKind==PanelKind.Folder?99:73;
        using(var dim=new SolidBrush(Color.FromArgb((int)(alpha*u),10,26,55)))g.FillRectangle(dim,ClientRectangle);
        if(u<=0)return;
        var rect=Blend(small,large,u);
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        var state=g.Save();
        if(FullPanel(panelKind)){
            int radius=Math.Min(Math.Min(rect.Width,rect.Height)/2,(int)((14+15*u)*Width/W));
            using(var path=Ui.Round(rect,radius))g.SetClip(path,CombineMode.Intersect);
        }
        var opacity=Math.Min(1f,u*5f);
        if(opacity>=1)g.DrawImage(surface,rect);
        else using(var attributes=new ImageAttributes()){
            attributes.SetColorMatrix(new ColorMatrix{Matrix33=opacity});
            g.DrawImage(surface,rect,0,0,surface.Width,surface.Height,GraphicsUnit.Pixel,attributes);
        }
        g.Restore(state);
    }

    // Keep the native windows at their final dimensions. Animating a rounded
    // clip avoids resizing WebView2, relaying out boards or reading user content.
    void LaunchWindow(Form window,Rectangle icon,Action reveal){
        FinishMotion();returning=false;
        windowSource=icon;
        if(!CanAnimate||!Visible||window.WindowState!=FormWindowState.Normal||window.Region!=null){
            Hide();reveal();return;
        }
        var source=RectangleToScreen(Pixels(icon));
        window.Region=new Region(Rectangle.Empty);
        if(!testing)window.Opacity=.05;
        try{
            reveal();
            window.Update();
            AnimateWindow(window,source,true,Hide);
        }catch{
            RestoreWindow(window);Hide();throw;
        }
    }
    void RestoreWindow(Form window){
        if(window.IsDisposed)return;
        var game=window as GameWindow;
        if(game!=null)game.ReleasePreview();
        window.Region=null;
        if(!testing&&window.Opacity>0)window.Opacity=1;
    }
    bool CloseWindowMotion(Form window,bool toFolder){
        if(!CanAnimate||!window.Visible||window.WindowState!=FormWindowState.Normal||
            window.Region!=null||!testing&&window.Opacity==0)return false;
        returning=true;
        folderOpen=toFolder;hover=pressed=focusIndex=-1;
        behind=true;
        try{
            Show();WindowState=FormWindowState.Normal;
            SetWindowPos(Handle,window.Handle,0,0,0,0,0x13);
            Invalidate();Update();
        }finally{behind=false;}
        Rectangle icon=toFolder||!launchedInFolder?windowSource:IconOrigin(currentFolder,false);
        AnimateWindow(window,RectangleToScreen(Pixels(icon)),false,delegate{
            returning=false;ShowHome(toFolder);
        });
        return true;
    }
    void AnimateWindow(Form window,Rectangle source,bool opening,Action done){
        var full=new Rectangle(Point.Empty,window.Size);
        source.Offset(-window.Left,-window.Top);
        source.X=Math.Max(0,Math.Min(full.Width-source.Width,source.X));
        source.Y=Math.Max(0,Math.Min(full.Height-source.Height,source.Y));
        var game=window as GameWindow;
        if(game!=null)game.PreparePreview();
        Animate(opening?270:195,delegate(float t){
            if(window.IsDisposed||!window.Visible||window.WindowState!=FormWindowState.Normal||
                window.Size!=full.Size){FinishMotion();return;}
            float u=Ease(opening?t:1-t);
            var rect=Blend(source,full,u);
            if(game!=null)game.ZoomPreview(rect);
            int radius=Math.Min(Math.Min(rect.Width,rect.Height)/2,Ui.Px(16)+(int)(Ui.Px(12)*Math.Sin(u*Math.PI)));
            using(var path=Ui.Round(rect,radius))window.Region=new Region(path);
            if(!testing&&window.Opacity>0)window.Opacity=.05+.95*Math.Min(1,u*2);
        },delegate{
            if(opening){RestoreWindow(window);done();}
            else{done();RestoreWindow(window);}
        });
    }
    public bool HandleReaderMotion(bool hide){
        if(!moving)return false;
        bool leaving=returning;
        FinishMotion();
        if(leaving&&hide)ToggleDesktop();
        return leaving;
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Launcher : Form {
    const int W=390,H=700,Columns=4,Rows=4;
    class App {
        public string Id,Name;
        public int Slot;
        public List<App> Children;
        public Action Open;
        public Action<Graphics> Icon;
    }
    readonly List<App> apps=new List<App>();
    readonly Timer tick=new Timer{Interval=1000};
    readonly NotifyIcon tray=new NotifyIcon();
    readonly bool testing;
    readonly string testUrl;
    readonly string wallpaperFile;
    Reader reader;
    bool inReader,help,dragging,quitting,hotkey;
    int theme,hover=-1,pressed=-1,focusIndex=-1,page;
    Point offset;
    Bitmap wallpaper;
    DateTime now=DateTime.Now;
    const int MinKey=1000,ExitKey=1001,ThemeKey=1002,HelpKey=1003,HideKey=1004,Prev=1005,Next=1006,ManageKey=1007;
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,Keys key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);

    public Launcher(bool test,string url){
        testing=test;testUrl=url;
        Text="摸鱼助手";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;KeyPreview=true;AutoScaleMode=AutoScaleMode.None;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-32)/(float)H,(area.Width-32)/(float)W));
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        using(var shape=Ui.Round(ClientRectangle,(int)(29*scale)))Region=new Region(shape);
        wallpaperFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader","wallpaper.txt");
        if(!testing){
            layoutDirectory=Path.GetDirectoryName(wallpaperFile);
            try{int n;if(int.TryParse(File.ReadAllText(wallpaperFile),out n)&&n>=0&&n<3)theme=n;}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }else{ShowInTaskbar=false;Opacity=0;}
        // Each app supplies its own artwork and launch action. The grid paginates automatically.
        apps.Add(new App{Id="reader",Name="微信读书",Icon=BookIcon,Open=OpenReader});
        apps.Add(NewFolder("games"));
        apps.Add(new App{Id="clock",Name="摸鱼时钟",Icon=ClockIcon,Open=OpenClock});
        apps.Add(new App{Id="memo",Name="备忘录",Icon=MemoPanel.DrawIcon,Open=OpenMemo});
        apps.Add(new App{Id="wood",Name="电子木鱼",Icon=WoodFish.DrawIcon,Open=OpenWood});
        coreApps=apps.ToArray();
        ScanPlugins();
        EnablePackageDrop();
        holdTimer.Tick+=delegate{LiftIcon();};
        slideTimer.Tick+=delegate{
            if(iconDrag==null||iconDrag.Slide.ElapsedMilliseconds>=SlideMs)slideTimer.Stop();
            Invalidate();
        };
        RefreshWallpaper();
        tray.Icon=Icon;tray.Text="摸鱼助手 · 双击显示桌面";
        var menu=new ContextMenuStrip();
        menu.Items.Add("助手桌面",null,delegate{ReturnHome(false);});
        menu.Items.Add("微信读书",null,delegate{OpenReader();});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("显示 / 隐藏    Alt + Q",null,delegate{if(inReader)reader.ToggleHide();else ToggleDesktop();});
        var pass=menu.Items.Add("切换鼠标穿透    Alt + X",null,delegate{if(inReader)reader.TogglePass();});
        menu.Opening+=delegate{pass.Visible=inReader;};
        menu.Items.Add("退出摸鱼助手",null,delegate{Close();});
        tray.ContextMenuStrip=menu;
        tray.DoubleClick+=delegate{FinishMotion();if(inReader)reader.RestorePage();else if(inGame)activeGame.Reveal();else if(inClock||inMemo||inWood)RevealPanel();else GoDesktop();};
        tray.Visible=!testing;
        frameTimer.Tick+=delegate{AdvanceMotion();};
        tick.Tick+=delegate{
            var t=DateTime.Now;
            if(now.Minute!=t.Minute||now.Date!=t.Date){now=t;Invalidate();}
        };
        VisibleChanged+=delegate{if(quitting)return;tick.Enabled=Visible;if(Visible){now=DateTime.Now;Invalidate();}};
        Shown+=delegate{
            BindHide();
#if TEST
            if(testing)BeginInvoke(new Action(TestLaunch));
#endif
        };
    }
    void BindHide(){if(!testing&&!hotkey)hotkey=RegisterHotKey(Handle,1,0x4001,Keys.Q);}
    void UnbindHide(){if(hotkey){UnregisterHotKey(Handle,1);hotkey=false;}}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&!inReader&&hotkey){if(!managing)ToggleDesktop();return;}
        base.WndProc(ref m);
    }
    void ToggleDesktop(){
        CancelPress();
        FinishMotion();
        if(inGame){if(activeGame.Visible&&activeGame.WindowState!=FormWindowState.Minimized)activeGame.Conceal();else activeGame.Reveal();return;}
        if(inClock||inMemo||inWood){
            if(Visible&&WindowState!=FormWindowState.Minimized){Hide();if(inMemo)memo.SavePending();}
            else RevealPanel();
            return;
        }
        if(Visible&&WindowState!=FormWindowState.Minimized)Hide();else GoDesktop();
    }
    void OpenReader(){
        if(quitting)return;
        CancelPress();
        FinishMotion();
        if(inMemo&&!memo.CanLeave())return;
        LeaveMemo();
        LeaveClock();
        LeaveWood();
        ParkGame();
        if(inReader){reader.RestorePage();return;}
        launchedInFolder=folderOpen&&games.Exists(a=>a.Open==OpenReader);
        folderOpen=launchedInFolder;
        if(reader==null||reader.IsDisposed)reader=new Reader(this,tray,testing,testUrl);
        inReader=true;UnbindHide();help=false;hover=pressed=-1;Cursor=Cursors.Default;
        tray.Text="摸鱼助手 · 双击返回微信读书";
        LaunchWindow(reader,AppOrigin(OpenReader),reader.ResumeReader);
    }
    public void GoDesktop(){ReturnHome(launchedInFolder&&(inReader||inClock||inMemo||inWood));}
    void ReturnHome(bool toFolder){
        if(quitting)return;
        CancelPress();
        FinishMotion();
        if(inMemo&&!memo.CanLeave())return;
        if((inClock||inMemo||inWood)&&Visible&&CanAnimate){
            launchedInFolder=toFolder;
            PresentPanel(inWood?PanelKind.Wood:inMemo?PanelKind.Memo:PanelKind.Clock,false);return;
        }
        if(inReader||inGame){
            var target=inReader?(Form)reader:(Form)activeGame;
            if(CloseWindowMotion(target,toFolder))return;
        }
        ShowHome(toFolder);
    }
    void ShowHome(bool toFolder){
        LeaveMemo();
        LeaveClock();
        LeaveWood();
        ParkGame();
        folderOpen=toFolder;help=false;hover=pressed=focusIndex=-1;
        if(inReader){inReader=false;reader.Park();}
        tray.Text="摸鱼助手 · 双击显示桌面";
        BindHide();Show();WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        Invalidate();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(inMemo&&!memo.CanLeave()){e.Cancel=true;return;}
        quitting=true;CancelPress();holdTimer.Dispose();slideTimer.Dispose();StopTransitions();UnbindHide();
        DisposePlugins();
        if(reader!=null&&!reader.IsDisposed)reader.Shutdown();
        tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();tick.Stop();tick.Dispose();
        if(wallpaper!=null)wallpaper.Dispose();
        base.OnFormClosing(e);
    }
    void RefreshWallpaper(){
        if(wallpaper!=null)wallpaper.Dispose();
        wallpaper=Seascape.Render(ClientSize,theme);
        Invalidate();
    }
    void ChangeTheme(){
        theme=(theme+1)%3;RefreshWallpaper();
        if(testing)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(wallpaperFile));
            File.WriteAllText(wallpaperFile,theme.ToString());
        }catch(Exception){tray.ShowBalloonTip(2500,"摸鱼助手","这次更换的壁纸未能保存。",ToolTipIcon.Info);}
    }
    int Pages {get{return apps.Count==0?1:apps[apps.Count-1].Slot/(Rows*Columns)+1;}}
    Rectangle Cell(int i){
        int slot=i%(Rows*Columns);
        return new Rectangle(15+90*(slot%Columns),196+94*(slot/Columns),90,90);
    }
    int Hit(Point p){
        int x=p.X*W/Width,y=p.Y*H/Height;
        if(help)return HelpKey;
        if(folderOpen)return FolderHit(x,y);
        if(new Rectangle(210,9,86,36).Contains(x,y))return ManageKey;
        if(y<50&&x>=300)return x>=342?ExitKey:MinKey;
        for(int i=0;i<apps.Count;i++)
            if(apps[i].Slot/(Rows*Columns)==page&&Cell(apps[i].Slot).Contains(x,y))return i;
        if(y>=604&&y<=676&&x>=29&&x<362)return ThemeKey+(x-29)/111;
        if(Pages>1&&y>=568&&y<603){
            if(x<W/2&&page>0)return Prev;
            if(x>=W/2&&page<Pages-1)return Next;
        }
        return -1;
    }
    void Run(int id){
        if(id<0||moving)return;
        if(folderOpen){RunFolder(id);return;}
        if(id<apps.Count){apps[id].Open();return;}
        switch(id){
            case ExitKey:Close();return;
            case MinKey:WindowState=FormWindowState.Minimized;break;
            case ThemeKey:ChangeTheme();break;
            case HelpKey:PresentPanel(PanelKind.Help,!help);break;
            case ManageKey:ManageApps();break;
            case HideKey:ToggleDesktop();break;
            case Prev:if(page>0)page--;focusIndex=-1;break;
            case Next:if(page+1<Pages)page++;focusIndex=-1;break;
        }
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        if(landingIcon!=null)FinishMotion();
        if(moving)return;
        focusIndex=-1;pressed=Hit(e.Location);dragging=pressed<0;offset=e.Location;Invalidate();
        if(IsIcon(pressed)){
            Capture=true;
            holdTimer.Start();
        }
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(moving)return;
        if(iconDrag!=null){MoveIcon(e.Location);return;}
        if(holdTimer.Enabled&&BeyondSlop(e.Location))CancelPress();
        if(dragging&&e.Button==MouseButtons.Left){
            var m=MousePosition;Location=new Point(m.X-offset.X,m.Y-offset.Y);return;
        }
        int id=Hit(e.Location);if(hover==id)return;
        hover=id;Cursor=id>=0?Cursors.Hand:Cursors.Default;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;
        if(iconDrag!=null){DropIcon(e.Location);return;}
        int id=pressed;
        bool click=id>=0&&Hit(e.Location)==id&&(!holdTimer.Enabled||!BeyondSlop(e.Location));
        holdTimer.Stop();dragging=false;pressed=-1;Capture=false;Invalidate();
        if(click)Run(id);
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(moving||holdTimer.Enabled||iconDrag!=null)return;
        if(folderOpen){RunFolder(e.Delta<0?Next:Prev);return;}
        if(!help&&Pages>1)Run(e.Delta<0?Next:Prev);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(landingIcon!=null)FinishMotion();
        if(holdTimer.Enabled||iconDrag!=null){
            if(key==Keys.Escape){CancelPress();return true;}
            if(!key.HasFlag(Keys.Alt))return true;
        }
        if(moving&&!key.HasFlag(Keys.Alt)){
            if(key==Keys.Escape)FinishMotion();
            return true;
        }
        if(inMemo){
            if(key==Keys.Escape){memo.Back();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        if(inWood){
            if(key==Keys.Escape){GoDesktop();return true;}
            if(key==Keys.Space||key==Keys.Enter||key==Keys.M){
                if((msg.LParam.ToInt64()&0x40000000L)==0)wood.Command(key);
                return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        if(inClock){
            if(key==Keys.Escape){workClock.Back();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        if(folderOpen&&FolderKeys(key))return true;
        if(key==Keys.Escape&&help){Run(HelpKey);return true;}
        if(key==Keys.Enter||key==Keys.Space){
            Run(help?HelpKey:focusIndex>=0?focusIndex:apps.FindIndex(a=>a.Slot/(Rows*Columns)==page));return true;
        }
        if(!help&&(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)||key==Keys.Right||key==Keys.Left)){
            var ids=new List<int>();
            for(int i=0;i<apps.Count;i++)ids.Add(i);
            ids.AddRange(new[]{ManageKey,ThemeKey,HelpKey,HideKey,MinKey,ExitKey});
            int dir=key==Keys.Left||key==(Keys.Shift|Keys.Tab)?-1:1;
            int index=ids.IndexOf(focusIndex);
            focusIndex=ids[(index<0?(dir<0?ids.Count-1:0):(index+dir+ids.Count)%ids.Count)];
            if(focusIndex<apps.Count)page=apps[focusIndex].Slot/(Rows*Columns);
            Invalidate();return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}

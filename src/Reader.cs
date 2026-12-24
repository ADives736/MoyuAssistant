using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

partial class Reader : Form {
    const string Home="https://weread.qq.com/";
    WebView2 web;
    readonly FloatingPage overlay=new FloatingPage();
    readonly CropView picker=new CropView();
    readonly NotifyIcon tray;
    readonly Launcher desktop;
    bool exiting;
    Chip desktopButton;
    readonly Panel bar=new Panel(),stage=new Panel();
    readonly Label status=new Label();
    readonly ToolTip tips=new ToolTip();
    readonly List<Chip> items=new List<Chip>();
    readonly string folder;
    Chip tint,percent,primary,select,okay,cancel;
    Color inkColor=Color.FromArgb(47,61,69);
    int strength=80;
    double zoom=1;
    bool ready,reading,hidden,busy,closing,pass,custom,placed,openingLogin;
    int generation;
    Bitmap frame;
    Rectangle crop;
    Size cropSize;
    readonly bool testing;
    readonly string testUrl;
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,Keys key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    readonly Keys[] keys={Keys.Q,Keys.W,Keys.X,Keys.Up,Keys.Down,Keys.Left,Keys.Right};
    readonly HashSet<int> registered=new HashSet<int>();

    [STAThread] static void Main(string[] args){
        try{
            SetProcessDPIAware();
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var g=Graphics.FromHwnd(IntPtr.Zero))Ui.Dpi=g.DpiX/96f;
            bool test=args.Length>0&&args[0]=="--test";
#if TEST
            if(test)Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
#else
            test=false;
#endif
            bool first;
            using(var m=new System.Threading.Mutex(true,test?"Local\\MoyuReadTest":"Local\\MoyuReadApp",out first)){
                if(!first){
                    if(test){Environment.ExitCode=2;return;}
                    MessageBox.Show("摸鱼助手已在运行。双击任务栏右侧的小鱼图标即可恢复。","摸鱼助手");return;
                }
                using(var app=new Launcher(test,args.Length>1?args[1]:""))Application.Run(app);
            }
        }
#if TEST
        catch(Exception ex){
            if(args.Length==0||args[0]!="--test")throw;
            Environment.ExitCode=1;
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"smoke.log"),"FAIL "+ex);
        }
#endif
        finally{HostFonts.DisposeAll();}
    }
    public Reader(Launcher owner,NotifyIcon icon,bool test,string url){
        desktop=owner;tray=icon;
        testing=test;testUrl=url;
        folder=test?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader");
        Text="摸鱼助手   ·   微信读书";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;BackColor=Color.White;
        var area=Screen.PrimaryScreen.WorkingArea;
        MinimumSize=new Size(Ui.Px(735),Ui.Px(410));
        Size=new Size(Math.Min(Ui.Px(1120),area.Width-32),Math.Min(Ui.Px(800),area.Height-40));
        if(test){ShowInTaskbar=false;Opacity=0;}
        BuildBar();
        picker.Dock=DockStyle.Fill;picker.Visible=false;picker.Finish=FinishCrop;
        stage.Dock=DockStyle.Fill;stage.Controls.Add(picker);
        Controls.Add(stage);Controls.Add(bar);Controls.Add(BuildFooter());
        stage.SizeChanged+=delegate{
            if(picker.Visible)FinishCrop(false);
            if(reading&&!hidden&&!testing)RestorePage();
            if(cropSize!=stage.ClientSize)custom=false;
        };
        overlay.Turn=Turn;overlay.Restore=RestorePage;overlay.Toggle=TogglePass;
        overlay.Adjust=Adjust;overlay.ChangeColor=ChooseColor;overlay.Zoom=ResizePage;
        Shown+=async delegate{await StartWeb();};
        FormClosing+=(s,e)=>{
            if(!exiting&&e.CloseReason==CloseReason.UserClosing){
                e.Cancel=true;desktop.GoDesktop();return;
            }
            closing=true;generation++;Register(false,true);loadTimer.Dispose();networkMenu.Dispose();
            overlay.Dispose();tips.Dispose();Replace(null);
        };
    }
    public void Shutdown(){exiting=true;Close();}
    public void ResumeReader(){
        hidden=false;Show();
        if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        Register(false,false);
        if(!testing){Activate();if(ready)web.Focus();}
    }
    public void Park(){
        generation++;hidden=true;Register(false,true);
        Hide();overlay.Hide();
        if(picker.Visible)FinishCrop(false);
        if(reading){reading=pass=false;Replace(null);Opacity=testing?0:1;}
    }
    Chip Add(string label,int width,string tip,Action action){
        var b=new Chip(label,action);b.Size=new Size(Ui.Px(width),Ui.Px(35));
        bar.Controls.Add(b);tips.SetToolTip(b,tip);items.Add(b);return b;
    }
    void BuildBar(){
        bar.Dock=DockStyle.Top;bar.Height=Ui.Px(60);bar.BackColor=Color.White;
        bar.Paint+=(s,e)=>{
            var g=e.Graphics;
            g.DrawLine(Pens.Gainsboro,Ui.Px(125),Ui.Px(20),Ui.Px(125),Ui.Px(40));
            g.DrawLine(Pens.Gainsboro,0,bar.Height-1,bar.Width,bar.Height-1);
        };
        desktopButton=new Chip("‹  返回桌面",desktop.GoDesktop){Bounds=new Rectangle(Ui.Px(10),Ui.Px(12),Ui.Px(105),Ui.Px(35)),Primary=true};
        bar.Controls.Add(desktopButton);
        tips.SetToolTip(desktopButton,"返回摸鱼助手桌面，保留当前页面");
        Add("‹",34,"后退",delegate{if(ready&&web.CanGoBack)web.GoBack();}).Font=HostFonts.Face(19);
        Add("刷新",49,"重新加载网页",delegate{if(ready)web.Reload();});
        Add("微信读书",84,"打开微信读书官网",GoHome);
        Add("登录 / 书架",97,"通过官方页面扫码或打开书架",Login);
        Add("示例",50,"试读离线示例",Demo);
        tint=Add("",36,"选择悬浮文字颜色",ChooseColor);tint.Swatch=inkColor;
        Add("−",29,"文字淡一点  Alt + ←",delegate{Adjust(-10);});
        percent=Add("80%",49,"点击恢复默认不透明度",delegate{Adjust(80-strength);});
        Add("+",29,"文字深一点  Alt + →",delegate{Adjust(10);});
        select=Add("框选",55,"拖动框选正文，双击确认",SelectArea);
        primary=Add("透明阅读",100,"进入或退出透明阅读  Alt + W",EnterReading);primary.Primary=true;
        cancel=Add("取消",70,"Esc",delegate{FinishCrop(false);});
        okay=Add("确认区域",100,"Enter",delegate{FinishCrop(true);});okay.Primary=true;
        okay.Visible=cancel.Visible=false;
        bar.Resize+=delegate{LayoutButtons();};LayoutButtons();
        status.Dock=DockStyle.Fill;status.BackColor=Ui.Pale;status.ForeColor=Ui.Green;
        status.Font=HostFonts.Face(9);status.TextAlign=ContentAlignment.MiddleLeft;status.AutoEllipsis=true;
        status.Padding=new Padding(Ui.Px(15),0,Ui.Px(6),0);
        Hint("正在启动微信读书…");
    }
    void LayoutButtons(){
        int x=Ui.Px(137),y=Ui.Px(12);
        for(int i=0;i<5;i++){items[i].Location=new Point(x,y);x+=items[i].Width;}
        int right=bar.Width-Ui.Px(12);
        for(int i=10;i>=5;i--){right-=items[i].Width;items[i].Location=new Point(right,y);if(i==10)right-=Ui.Px(4);}
        okay.Location=primary.Location;cancel.Location=new Point(okay.Left-cancel.Width-Ui.Px(8),y);
    }
    void Hint(string msg){status.Text=msg;}
    void Guide(){
        Hint("Alt + W 透明阅读    ·    Alt + Q 隐藏 / 恢复    ·    Alt + ↑ ↓ 翻页    ·    Alt + X 穿透");
        if(!testing&&registered.Count<2)Hint("部分快捷键已被占用。可用工具栏切换模式，双击托盘小鱼返回。");
    }
    static bool Allowed(string url){
        Uri u;return Uri.TryCreate(url,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.IsDefaultPort&&
            (u.Host=="weread.qq.com"||u.Host=="open.weixin.qq.com"||u.Host=="weixin.qq.com"||u.Host=="login.weixin.qq.com");
    }
    bool Official(){return ready&&web.Source!=null&&web.Source.Host=="weread.qq.com";}
    bool IsDemo(){return ready&&web.Source!=null&&web.Source.Scheme=="about";}
    async Task StartWeb(){
        try{
            Directory.CreateDirectory(folder);LoadPrefs();
            direct=ReadMode();
            await OpenBrowser(direct);
            if(closing)return;
            UpdateNetworkButtons(true);
#if TEST
            if(testing){await RunTests();return;}
#endif
            if(!hidden)Register(false,false);GoHome();
        }catch(Exception ex){
            if(closing)return;
#if TEST
            if(testing){Fail(ex);return;}
#endif
            Hint("微信读书启动失败，请检查 WebView2 运行时或点「重新连接」。错误码 "+ex.HResult.ToString("X8"));
            UpdateNetworkButtons(true);
        }
    }
    void GoHome(){if(ready)web.CoreWebView2.Navigate(Home);}
    async void Login(){
        if(!ready||openingLogin)return;
        openingLogin=true;
        var loginView=web;
        Hint("正在等待微信读书加载登录入口…");
        try{
            if(!Official()){GoHome();}
            for(int i=0;i<135&&!closing&&!reading&&loginView==web&&ready;i++){
                if(Official()){
                    var result=await web.ExecuteScriptAsync(@"(()=>{
                    if(document.querySelector('.wr_login_modal_wrapper'))return 'opened';
                    if(document.readyState==='loading')return 'loading';
                    const nodes=Array.from(document.querySelectorAll('.wr_index_page_top_section_header_action_link,.readerTopBar_link'));
                    for(let word of ['登录','我的书架','书架']){
                        let el=nodes.find(x=>x.textContent.trim()===word);
                        if(el){
                            el.click();
                            return word==='登录'&&location.pathname==='/'?'check':'opened';
                        }
                    }return document.readyState==='complete'?'missing':'loading'})()");
                    if(loginView!=web||!ready||closing)return;
                    if(result=="\"opened\""){Hint("请在微信读书官方页面操作。登录后可从书架选择书籍。");return;}
                    if(result=="\"check\""){
                        // The homepage can render before its click handlers are installed.
                        await Task.Delay(1500);
                        if(loginView!=web||!ready||closing||!Official()||web.Source.AbsolutePath!="/")return;
                        i+=4;
                    }
                    if(result=="\"missing\""){if(web.Source.AbsolutePath!="/")GoHome();else break;}
                }
                if(i>3&&IsDemo())return;
                await Task.Delay(350);
            }
            if(!closing&&loginView==web&&ready&&!reading&&!IsDemo())Hint("登录入口未就绪，请点「重新连接」或切换网络模式。");
        }catch(Exception){if(!closing&&loginView==web&&ready)Hint("请直接使用网页里的登录按钮。");}
        finally{if(loginView==web)openingLogin=false;}
    }
    void Demo(){
        if(!ready)return;
        using(var reader=new StreamReader(typeof(Reader).Assembly.GetManifestResourceStream("demo.html")))
            web.NavigateToString(reader.ReadToEnd());
    }
    void LoadPrefs(){
        try{
            string[] p=File.ReadAllLines(Path.Combine(folder,"style.txt"));
            inkColor=Color.FromArgb(int.Parse(p[0])|unchecked((int)0xff000000));
            strength=Math.Max(10,Math.Min(100,int.Parse(p[1])));
            zoom=Math.Max(50,Math.Min(175,int.Parse(p[2])))/100.0;
        }catch(Exception){}
        tint.Swatch=inkColor;tint.Invalidate();percent.Text=strength+"%";
    }
    void SavePrefs(){
        if(!ready||testing)return;
        try{File.WriteAllLines(Path.Combine(folder,"style.txt"),new[]{inkColor.ToArgb().ToString(),strength.ToString(),Math.Round(zoom*100).ToString()});}
        catch(Exception){Hint("无法保存偏好设置，本次仍可使用。");}
    }
    void ChooseColor(){
        using(var dialog=new ColorDialog{Color=inkColor,FullOpen=true}){
            if(dialog.ShowDialog(reading?(Form)overlay:this)==DialogResult.OK){
                tint.Swatch=inkColor=dialog.Color;tint.Invalidate();PaintInk();SavePrefs();
            }
        }
    }
    void Adjust(int delta){strength=Math.Max(10,Math.Min(100,strength+delta));percent.Text=strength+"%";PaintInk();SavePrefs();}
    void ResizePage(int delta){zoom=Math.Max(.5,Math.Min(1.75,zoom+delta*.1));PaintInk();SavePrefs();}
}



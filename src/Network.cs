using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class Reader {
    const int SlowPageMs=20000;
    readonly Timer loadTimer=new Timer{Interval=SlowPageMs};
    readonly ContextMenuStrip networkMenu=new ContextMenuStrip();
    readonly ToolStripMenuItem directItem=new ToolStripMenuItem("直连（默认）");
    readonly ToolStripMenuItem systemItem=new ToolStripMenuItem("系统代理");
    Chip modeButton,reconnectButton;
    bool direct=true,reconnecting,webExited;
    ulong? pendingNavigation;
    string pendingUrl,retryUrl=Home;
    string ModeFile {get{return Path.Combine(folder,"network.txt");}}

    Panel BuildFooter(){
        var footer=new Panel{Dock=DockStyle.Bottom,Height=Ui.Px(40),BackColor=Ui.Pale};
        modeButton=new Chip("",delegate{
            networkMenu.Show(modeButton,new Point(0,0),ToolStripDropDownDirection.AboveRight);
        }){Width=Ui.Px(125),Dock=DockStyle.Right};
        reconnectButton=new Chip("重新连接",async delegate{await Reconnect(direct);})
            {Width=Ui.Px(92),Dock=DockStyle.Right};
        directItem.Click+=async delegate{if(!direct)await Reconnect(true);};
        systemItem.Click+=async delegate{if(direct)await Reconnect(false);};
        networkMenu.Items.AddRange(new ToolStripItem[]{directItem,systemItem});
        tips.SetToolTip(modeButton,"直连忽略 Windows 系统代理。切换模式会重新打开页面。");
        tips.SetToolTip(reconnectButton,"重启内置浏览器并重新打开微信读书");
        footer.Controls.Add(status);footer.Controls.Add(modeButton);footer.Controls.Add(reconnectButton);
        footer.Padding=new Padding(0,Ui.Px(3),Ui.Px(8),Ui.Px(3));
        loadTimer.Tick+=delegate{
            loadTimer.Stop();
            if(pendingNavigation.HasValue&&!closing)
                Hint("加载已超时（20 秒），仍在尝试。可点「重新连接」或切换网络模式。");
        };
        UpdateNetworkButtons(false);
        return footer;
    }
    void UpdateNetworkButtons(bool enabled){
        directItem.Checked=direct;systemItem.Checked=!direct;
        modeButton.Text=direct?"网络 · 直连 ▾":"网络 · 系统代理 ▾";
        modeButton.Enabled=reconnectButton.Enabled=enabled;
    }
    bool ReadMode(){
        try{return File.ReadAllText(ModeFile).Trim()!="system";}
        catch(IOException){return true;}
        catch(UnauthorizedAccessException){return true;}
    }
    bool SaveMode(){
        try{File.WriteAllText(ModeFile,direct?"direct":"system");return true;}
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
    static string ReadingUrl(string url){
        if(!Allowed(url))return Home;
        var u=new Uri(url);
        if(u.Host!="weread.qq.com")return Home;
        if(u.AbsolutePath.StartsWith("/web/reader/",StringComparison.Ordinal)||
           u.AbsolutePath=="/web/shelf")return u.AbsoluteUri;
        // Never replay a sign-in callback, payment or other action.
        return Home;
    }
    void BeginLoad(ulong id,string url){
        if(pendingNavigation!=id){
            loadTimer.Stop();
            pendingNavigation=id;
            Hint("正在打开页面…");
            if(Allowed(url))loadTimer.Start();
        }
        pendingUrl=url;
    }
    void EndLoad(ulong id,bool success){
        if(pendingNavigation!=id)return;
        loadTimer.Stop();pendingNavigation=null;
        retryUrl=success?null:ReadingUrl(pendingUrl);
        pendingUrl=null;
        if(success)Guide();
        else Hint("页面加载失败，请点「重新连接」或切换网络模式。");
    }
    async Task OpenBrowser(bool useDirect){
        var options=new CoreWebView2EnvironmentOptions();
        if(useDirect)options.AdditionalBrowserArguments="--no-proxy-server";
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"WebView"),options);
        if(closing)return;
        var view=new WebView2{Dock=DockStyle.Fill};
        web=view;webExited=false;stage.Controls.Add(view);
        await view.EnsureCoreWebView2Async(env);
        if(closing)return;
        var core=view.CoreWebView2;
        core.Settings.IsPasswordAutosaveEnabled=false;core.Settings.IsGeneralAutofillEnabled=false;
        core.Settings.AreDevToolsEnabled=false;core.Settings.IsStatusBarEnabled=false;
        core.Settings.IsWebMessageEnabled=false;
        core.NewWindowRequested+=(s,e)=>{
            e.Handled=true;
            if(view!=web||closing||!ready)return;
            if(Allowed(e.Uri))core.Navigate(e.Uri);else Hint("已阻止打开外部网站。");
        };
        core.NavigationStarting+=(s,e)=>{
            if(view!=web||closing||!ready)return;
            if(!Allowed(e.Uri)&&e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase)){
                e.Cancel=true;Hint("已阻止跳转到外部网站。");return;
            }
            if(reading||picker.Visible){
                if(hidden){reading=false;pass=false;generation++;Replace(null);Opacity=testing?0:1;FinishCrop(false);}
                else RestorePage();
            }
            custom=false;BeginLoad(e.NavigationId,e.Uri);
        };
        core.NavigationCompleted+=(s,e)=>{
            if(!closing&&view==web&&ready)EndLoad(e.NavigationId,e.IsSuccess);
        };
        core.ProcessFailed+=(s,e)=>{
            if(closing||view!=web||!ready)return;
            if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited){
                webExited=true;ready=false;
            }
            loadTimer.Stop();
            if(!hidden)RestorePage();
            Hint("浏览器进程异常，请点「重新连接」。");
        };
        ready=true;
    }

    // WebView2 instances sharing a profile must use identical browser arguments.
    // Release the old browser before changing the proxy without losing its cookies.
    async Task ReleaseBrowser(){
        var old=web;web=null;
        if(old==null)return;
        CoreWebView2Environment env=null;
        var done=new TaskCompletionSource<bool>();
        EventHandler<CoreWebView2BrowserProcessExitedEventArgs> exited=(s,e)=>done.TrySetResult(true);
        try{
            if(!webExited&&old.CoreWebView2!=null){
                env=old.CoreWebView2.Environment;
                env.BrowserProcessExited+=exited;
            }
        }catch(InvalidOperationException){env=null;}
        finally{stage.Controls.Remove(old);old.Dispose();}
        if(env!=null){
            await Task.WhenAny(done.Task,Task.Delay(6000));
            env.BrowserProcessExited-=exited;
        }
    }
    async Task Reconnect(bool useDirect){
        if(closing||reconnecting||reading||busy)return;
        if(picker.Visible)FinishCrop(false);
        if(pendingUrl!=null)retryUrl=ReadingUrl(pendingUrl);
        else if(retryUrl==null&&ready&&web.Source!=null)retryUrl=ReadingUrl(web.Source.AbsoluteUri);
        if(retryUrl==null)retryUrl=Home;
        reconnecting=true;ready=false;openingLogin=false;generation++;
        pendingNavigation=null;pendingUrl=null;loadTimer.Stop();
        UpdateNetworkButtons(false);
        Hint(useDirect?"正在直连微信读书…":"正在通过系统代理重新连接…");
        try{
            await ReleaseBrowser();
            if(closing)return;
            await OpenBrowser(useDirect);
            if(closing)return;
            bool changed=direct!=useDirect;
            direct=useDirect;
            web.CoreWebView2.Navigate(retryUrl);
            if(changed&&!SaveMode()&&!testing)
                tray.ShowBalloonTip(4000,"网络模式未保存","本次切换成功，下次启动时请重新选择。",ToolTipIcon.Info);
        }catch(Exception ex){
            if(closing)return;
            ready=false;
            Hint("重连失败，请稍后再试或切换网络模式。");
            if(testing)throw new InvalidOperationException("Reconnect failed",ex);
        }finally{
            reconnecting=false;
            if(!closing)UpdateNetworkButtons(true);
        }
    }
}

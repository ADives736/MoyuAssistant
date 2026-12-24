using System;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class Reader {
    static string LogName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"smoke.log");
    static void Log(string value){File.AppendAllText(LogName,value+Environment.NewLine);}
    void Fail(Exception ex){Environment.ExitCode=1;Log("FAIL "+ex);desktop.Close();}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Log("PASS "+message);}
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    bool HasDirectFlag(){
        using(var p=new System.Management.ManagementObject("Win32_Process.Handle='"+web.CoreWebView2.BrowserProcessId+"'")){
            return ((string)p["CommandLine"]).Contains("--no-proxy-server");
        }
    }
    async Task CheckNetwork(){
        Check(direct&&directItem.Checked&&HasDirectFlag(),"direct default browser arguments");
        Check(ReadingUrl("https://open.weixin.qq.com/login?code=abc")==Home,"do not replay login");
        loadTimer.Interval=100;
        BeginLoad(501,Home);
        EndLoad(500,true);
        await Task.Delay(400);
        Check(status.Text.Contains("超时")&&reconnectButton.Enabled&&!loadTimer.Enabled,"slow load warning ignores stale navigation");
        var footer=status.Parent;
        using(var bmp=new Bitmap(footer.Width,footer.Height)){
            footer.DrawToBitmap(bmp,footer.ClientRectangle);bmp.Save(Path.Combine(folder,"network.png"));
        }
        EndLoad(501,true);
        Check(!status.Text.Contains("超时")&&!pendingNavigation.HasValue,"late success clears warning");
        BeginLoad(502,Home);EndLoad(502,false);
        Check(status.Text.Contains("加载失败")&&!loadTimer.Enabled,"failed navigation clears timer");
        loadTimer.Interval=SlowPageMs;
        if(testUrl!="online")return;
        var pid=web.CoreWebView2.BrowserProcessId;
        await Reconnect(false);
        Check(ready&&!direct&&!ReadMode()&&systemItem.Checked&&web.CoreWebView2.BrowserProcessId!=pid&&!HasDirectFlag(),"switch to system proxy and save setting");
        await WaitFor("document.querySelector('.wr_index_page_top_section_header_action_link')");
        Log("PASS system proxy official home");
        pid=web.CoreWebView2.BrowserProcessId;
        await Reconnect(true);
        Check(ready&&direct&&ReadMode()&&web.CoreWebView2.BrowserProcessId!=pid&&HasDirectFlag(),"switch back to direct and save setting");
        await WaitFor("document.querySelector('.wr_index_page_top_section_header_action_link')");
        Log("PASS direct official home");
    }
    async Task WaitFor(string condition){
        for(int i=0;i<220;i++){
            await Task.Delay(250);
            if(await web.ExecuteScriptAsync("!!("+condition+")")=="true")return;
        }
        Log(await web.ExecuteScriptAsync("[document.readyState,location.hostname,document.querySelectorAll('script').length]"));
        throw new Exception("Timeout "+condition+" "+status.Text);
    }
    async Task RunTests(){
        File.WriteAllText(LogName,"Testing "+web.CoreWebView2.Environment.BrowserVersionString+Environment.NewLine);
        try{
            Check(Allowed(Home)&&!Allowed("https://weread.qq.com.example.org/")&&!Allowed("http://weread.qq.com/"),"origin rules");
            using(var bg=new Bitmap(200,100)){
                using(var g=Graphics.FromImage(bg)){
                    g.Clear(Color.FromArgb(26,26,26));g.FillRectangle(Brushes.White,55,23,13,23);
                }
                using(var result=Ink.Extract(bg,new Rectangle(25,11,130,70),Color.Red,80,true)){
                    Check(result.GetPixel(5,5).A==0&&result.GetPixel(36,19).A==204,"dark background and offset crop");
                }
            }
            using(var bmp=new Bitmap(bar.Width,bar.Height)){bar.DrawToBitmap(bmp,bar.ClientRectangle);bmp.Save(Path.Combine(folder,"bar.png"));}
            Demo();await WaitFor("document.querySelector('article[data-demo]')");
            await Task.Delay(550);
            var original=web;
            await web.ExecuteScriptAsync("window.scrollTo(0,120)");
            desktopButton.PerformClick();
            Check(!Visible&&desktop.Visible,"back to launcher");
            desktop.TestReaderClick();
            await Task.Delay(400);
            Check(Visible&&!desktop.Visible&&original==web&&await web.ExecuteScriptAsync("scrollY>100")=="true","resume reader at previous scroll position");
            await web.ExecuteScriptAsync("window.scrollTo(0,0)");
            await Task.Delay(300);
            Log("demo "+web.Source);
            await BeginReading(true);Check(picker.Visible,"crop picker");
            picker.Box=new Rectangle(stage.Width/4,stage.Height/3,stage.Width/2,stage.Height/3);
            FinishCrop(true);
            Log("reading="+reading+" visible="+overlay.Visible+" bounds="+overlay.Bounds+" stage="+stage.ClientSize+" frame="+frame.Size+" crop="+crop+" dpi="+Ui.Dpi);
            Check(reading&&overlay.Visible&&Math.Abs(overlay.Width-stage.Width/2)<4,"layered window size");
            TogglePass();Check((GetWindowLong(overlay.Handle,-20)&32)!=0,"mouse pass through");
            TogglePass();Check((GetWindowLong(overlay.Handle,-20)&32)==0,"mouse capture restored");
            ToggleHide();Check(hidden&&!overlay.Visible,"hide");ToggleHide();Check(overlay.Visible,"show");
            RestorePage();custom=false;
            await BeginReading(false);
            Check(reading,"auto crop");
            using(var result=Ink.Extract(frame,crop,inkColor,strength,true)){
                int count=0,blank=0;
                for(int y=0;y<result.Height;y+=3)for(int x=0;x<result.Width;x+=3){
                    int a=result.GetPixel(x,y).A;if(a>90)count++;if(a==0)blank++;
                }
                Check(count>150&&blank>count*5,"transparent paper and visible ink");
                result.Save(Path.Combine(folder,"sample.png"));
            }
            using(var before=new Bitmap(frame)){
                Log(await web.ExecuteScriptAsync("[scrollY,innerHeight,document.scrollingElement.scrollHeight]"));
                await TurnPage(1);
                Log(await web.ExecuteScriptAsync("[scrollY,innerHeight]"));
                Check(reading&&Changed(before,frame),"page down redraw");
                using(var down=new Bitmap(frame)){
                    await TurnPage(-1);
                    Log(await web.ExecuteScriptAsync("[scrollY,innerHeight]"));
                    Check(reading&&Changed(down,frame)&&await web.ExecuteScriptAsync("scrollY<1")=="true","page up redraw");
                }
            }
            RestorePage();
            await CheckNetwork();
            if(testUrl=="online"){
                Login();
                await WaitFor("document.querySelector('.wr_login_modal_wrapper iframe, .wr_login_modal_qr_img')");
                Log("PASS official login dialog");
                web.CoreWebView2.Navigate(Home+"web/reader/fd232e40720a8cd2fd23457");
                await WaitFor("document.querySelector('.renderTarget_pager_button')");await Task.Delay(1500);
                var readerPath=web.Source.AbsolutePath;
                var oldPid=web.CoreWebView2.BrowserProcessId;
                await Reconnect(direct);
                await WaitFor("document.querySelector('.renderTarget_pager_button')");await Task.Delay(1500);
                Check(web.Source.AbsolutePath==readerPath&&web.CoreWebView2.BrowserProcessId!=oldPid&&HasDirectFlag(),"reconnect restores book page");
                await BeginReading(false);Check(reading&&crop.Width>200,"official reader "+crop.Size);
                await TurnPage(1);Check(reading,"official next button dispatched");
                RestorePage();
            }
            Close();
            Check(desktop.Visible&&!IsDisposed,"reader close returns to launcher");
            desktop.TestMotion();
            Log("DONE");desktop.Close();
        }catch(Exception ex){Fail(ex);}
    }
    static bool Changed(Bitmap a,Bitmap b){
        int count=0;
        for(int y=0;y<a.Height;y+=7)for(int x=0;x<a.Width;x+=7)
            if(a.GetPixel(x,y)!=b.GetPixel(x,y))count++;
        return count>100;
    }
}
partial class Launcher {
    static void Require(bool condition,string reason){if(!condition)throw new Exception(reason);}
    static void Shot(Form f,string file){
        using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
            if(f is PinballWindow){
                using(var g=Graphics.FromImage(bmp))((PinballWindow)f).TestRender(g);
            }else f.DrawToBitmap(bmp,f.ClientRectangle);
            bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file+".png"));
        }
    }
    void TestArcade(){
        Require(apps.Exists(a=>a.Name=="迷你游戏")&&games.Exists(a=>a.Name=="星港弹球"),"game registration");
        Run(Hit(new Point(150*Width/W,220*Height/H)));
        Require(folderOpen&&!inGame,"desktop folder");
        Shot(this,"folder");
        Run(Hit(new Point(93*Width/W,236*Height/H)));
        Require(inGame&&pinball.Visible&&!Visible,"start pinball");
        Shot(pinball,"pinball");
        var m=pinball.TestGame;
        pinball.KeyCheck(Keys.Space,true);
        for(int i=0;i<180;i++)m.Step();
        Require(m.Power>.5&&m.State==Pinball.Phase.Ready,"plunger");
        pinball.KeyCheck(Keys.Space,false);
        for(int i=0;i<400;i++)m.Step();
        Require(m.State==Pinball.Phase.Playing&&m.Entered,"launch");
        Shot(pinball,"play");
        pinball.KeyCheck(Keys.P,false);
        double x=m.X,y=m.Y;m.Step();
        Require(m.Paused&&m.X==x&&m.Y==y,"pause");
        pinball.KeyCheck(Keys.P,false);
        ToggleDesktop();Require(!pinball.Visible&&m.Paused,"hide game");
        ToggleDesktop();Require(pinball.Visible&&m.Paused,"reveal paused game");
        pinball.KeyCheck(Keys.Escape,false);
        Require(!inGame&&folderOpen&&Visible&&!pinball.Visible,"back to folder");
        RunFolder(GameKey);
        Require(inGame&&pinball.TestGame==m&&m.Paused,"resume saved game");
        pinball.KeyCheck(Keys.P,false);
        for(int side=0;side<2;side++){
            m.X=side==0?199:299;m.Y=676;m.Vx=0;m.Vy=210;
            var k=side==0?Keys.Left:Keys.Right;
            pinball.KeyCheck(k,true);for(int i=0;i<20;i++)m.Step();
            Require(m.Vy< -400,"flipper impulse "+side);
            pinball.KeyCheck(k,false);for(int i=0;i<50;i++)m.Step();
        }
        m.NewGame();m.State=Pinball.Phase.Playing;m.Entered=true;
        foreach(var b in m.Bumps){m.X=b.X;m.Y=b.Y-41;m.Vy=100;m.Vx=0;m.Step();}
        Require(m.Stage==1&&m.Score>=5000,"bumpers");
        for(int i=0;i<3;i++){m.X=167+82*i;m.Y=119.9;m.Vy=160;m.Vx=0;m.Step();}
        Require(m.Stage==2,"top lanes");
        for(int i=0;i<2;i++){m.X=i==0?59:439;m.Y=336;m.Vx=i==0?-180:180;m.Vy=0;m.Step();}
        Require(m.Stage==0&&m.Round==2,"side targets");
        for(int i=0;i<4;i++){
            if(i>=2)m.Age=7; // Simulate a drain after the new ball's shield expires.
            m.State=Pinball.Phase.Playing;m.Y=790;m.X=245;m.Vy=100;m.Step();
            for(int j=0;j<412;j++)m.Step();
            if(i==0)Require(m.Ball==1&&!m.SaveAvailable,"one-time shield");
            if(i==1||i==2)Require(m.Ball==i+1&&m.SaveAvailable,"fresh shield on the next ball");
        }
        Require(m.State==Pinball.Phase.Over&&m.Ball==3&&m.Best>0,"three balls");
        pinball.KeyCheck(Keys.Enter,false);
        Require(m.Score==0&&m.Best>0&&m.Ball==1,"restart");
        pinball.Close();Require(Visible&&folderOpen,"close to folder");
        RunFolder(FolderBack);
        Require(!folderOpen&&!inGame&&reader==null,"return desktop");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"arcade.log"),"PASS folder, launch, controls, resume, collision, missions, shield, three balls, restart, close");
    }
    public void TestReaderClick(){Run(Hit(new Point(60*Width/W,226*Height/H)));}
    void TestLaunch(){
        try{
            if(reader!=null||!Visible)throw new Exception("Launcher lazy startup failed");
            if(testUrl=="plugins"){TestPlugins();Close();return;}
            if(testUrl=="wild"){OpenFolder();RunFolder(GameKey+2);landlord.TestWildMode();Close();return;}
            if(testUrl=="spider"){TestSpider();Close();return;}
            if(testUrl=="link"){TestLink();Close();return;}
            if(testUrl=="xiangqi"){TestXiangqi();Close();return;}
            if(testUrl=="sudoku"){TestSudoku();Close();return;}
            if(testUrl=="reversi"){TestReversi();Close();return;}
            if(testUrl=="drag"){TestIconDrag();Close();return;}
            TestWoodFish();
            if(testUrl=="wood"){Close();return;}
            TestMemo();
            if(testUrl=="memo"){TestMemoExit();return;}
            for(int i=0;i<4;i++){
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"home"+i+".png"));
                }
                if(i<3)Run(ThemeKey);
                if(i==2)Run(HelpKey);
            }
            Run(HelpKey);
            ToggleDesktop();ToggleDesktop();
            TestIconDrag();
            TestClock();
            TestArcade();
            TestSpider();
            TestMines();
            TestTide();
            TestLink();
            TestXiangqi();
            TestSudoku();
            TestReversi();
            TestLandlord();
            TestReaderClick();
            if(!inReader||Visible||reader==null)throw new Exception("Failed to launch reader");
        }catch(Exception ex){
            Environment.ExitCode=1;
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"smoke.log"),"FAIL "+ex);
            Close();
        }
    }
}
partial class Launcher {
    void TestClock(){
        Run(Hit(new Point(240*Width/W,220*Height/H)));
        Require(inClock&&workClock.Visible&&reader==null,"clock icon");
        workClock.TestSettings();
        ToggleDesktop();Require(!Visible,"hide clock");
        ToggleDesktop();Require(Visible&&inClock&&workClock.Visible,"restore clock");
        workClock.Back();Require(Visible&&!inClock&&!workClock.Visible,"back from clock");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"clock.log"),"PASS schedule, monthly/daily/hourly, break, rest days, midnight, validation, local encryption, clock navigation");
    }
}
partial class WorkClock {
    static void Verify(bool ok,string why){if(!ok)throw new Exception("clock "+why);}
    void SnapshotFile(string name){
        using(var image=new Bitmap(Width,Height)){
            DrawToBitmap(image,ClientRectangle);
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    public void TestSettings(){
        config=new WorkShift();
        SnapshotFile("clock-empty");Edit();
        // Synthetic fixture: 21.75 paid days at 1,000 units/day. No user settings are read.
        money.Text="21750";end.Text=start.Text;Commit();Verify(editing&&error!=null,"empty shift");
        end.Text="18:00";restEnd.Text="11:00";Commit();Verify(editing&&error!=null,"bad break");
        restEnd.Text="13:00";days.Text="0";Commit();Verify(editing&&error!=null,"bad divisor");
        days.Text="21.75";Commit();Verify(!editing&&config.Salary==21750m,"save "+error);
        var c=WorkShift.Read(path);
        Verify(c.Salary==config.Salary&&c.Days==21.75m&&c.Week==31,"encrypted roundtrip");
        SnapshotFile("clock");
        var hideSpot=new Point(318*Width/390,461*Height/700);
        var click=new MouseEventArgs(MouseButtons.Left,1,hideSpot.X,hideSpot.Y,0);
        OnMouseDown(click);OnMouseUp(click);
        Verify(config.Masked&&WorkShift.Read(path).Masked,"mask and persist");
        OnMouseDown(click);OnMouseUp(click);
        Verify(!config.Masked,"unmask");
        Edit();SnapshotFile("clock-settings");CancelEdit();
        var day=new DateTime(2026,12,18);
        var pre=c.At(day.AddHours(8));
        Verify(pre.Paid==0&&pre.Earned==0&&pre.Left==36000&&pre.Status==WorkShift.Period.Before,"before");
        var lunch=c.At(day.AddHours(12));
        Verify(lunch.Status==WorkShift.Period.Break&&lunch.Paid==10800&&lunch.Earned==375m,"lunch");
        var endBreak=c.At(day.AddHours(13));
        Verify(endBreak.Status==WorkShift.Period.Working&&endBreak.Earned==375m&&endBreak.Left==18000,"after lunch");
        var late=c.At(day.AddHours(19));
        Verify(late.Earned==1000m&&late.Left==0&&late.Fraction==1&&late.Status==WorkShift.Period.After,"after work");
        var sat=c.At(day.AddDays(1).AddHours(16));
        Verify(sat.Status==WorkShift.Period.Off&&sat.Earned==0&&sat.Paid==0,"weekend");
        c.Basis=WorkShift.Pay.Daily;c.Salary=800;
        Verify(c.At(day.AddHours(14)).Earned==400m,"daily pay");
        c.Basis=WorkShift.Pay.Hourly;c.Salary=36;c.HasBreak=false;
        Verify(c.At(day.AddHours(9).AddSeconds(1)).Earned==.01m&&c.At(day.AddHours(18)).Earned==324m,"hourly");
        c.Start=22*60;c.End=6*60;c.HasBreak=true;c.BreakStart=23*60+30;c.BreakEnd=30;
        var night=c.At(day.AddDays(1));
        Verify(c.Error()==null&&night.Day==day&&night.Status==WorkShift.Period.Break&&night.Left==21600&&night.Earned==54,"overnight");
        Verify(c.At(day.AddDays(1).AddHours(6)).Earned==252,"night end");
        Verify(c.At(day.AddDays(1).AddHours(7)).Earned==252,"settled night shift");
        Verify(c.At(day.AddDays(1).AddHours(22)).Status==WorkShift.Period.Off,"no Saturday shift");
        c.Week=0;Verify(c.Error()!=null,"empty work week");
        config=new WorkShift();config.Save(path);
    }
}


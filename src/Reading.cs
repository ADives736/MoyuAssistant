using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Reader {
    void Register(bool active,bool release){
        if(testing)return;
        for(int i=0;i<keys.Length;i++){
            if(!release&&(i<2||active)){
                if(!registered.Contains(i)&&RegisterHotKey(Handle,i+1,0x4001,keys[i]))registered.Add(i);
            }else if(registered.Remove(i))UnregisterHotKey(Handle,i+1);
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&!closing){
            int i=m.WParam.ToInt32()-1;
            if(desktop.HandleReaderMotion(i==0))return;
            if(i==0)ToggleHide();
            else if(!hidden){
                if(i==1){if(reading||picker.Visible)RestorePage();else EnterReading();}
                if(i==2)TogglePass();
                if(i==3||i==4)Turn(i==3?-1:1);
                if(i==5||i==6)Adjust(i==5?-10:10);
            }
            return;
        }
        base.WndProc(ref m);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(picker.Visible&&(key==Keys.Escape||key==Keys.Enter)){FinishCrop(key==Keys.Enter);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    public void ToggleHide(){
        if(desktop.HandleReaderMotion(true))return;
        hidden=!hidden;
        if(hidden){
            if(!reading)generation++;
            overlay.Hide();Hide();Register(false,false);
        }else{
            Show();WindowState=FormWindowState.Normal;
            if(reading){Register(true,false);PaintInk();}
            else Activate();
        }
    }
    public void RestorePage(){
        generation++;hidden=reading=pass=false;Register(false,false);
        if(!testing)tray.Text="摸鱼助手 · 双击返回微信读书";
        overlay.Hide();if(picker.Visible)FinishCrop(false);
        Replace(null);Opacity=testing?0:1;
        if(!Visible)Show();
        if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing){Activate();if(ready)web.Focus();}
        Guide();
    }
    public void TogglePass(){
        if(!reading||hidden)return;
        pass=!pass;PaintInk();
        if(!testing)tray.Text=pass?"摸鱼助手 · 已穿透，Alt + X 关闭":"摸鱼助手 · 双击返回微信读书";
    }
    async Task<Bitmap> CapturePage(){
        using(var ms=new MemoryStream()){
            await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
            ms.Position=0;
            using(var raw=new Bitmap(ms)){
                var size=web.ClientSize;
                if(Math.Abs(size.Width-raw.Width)<=2&&Math.Abs(size.Height-raw.Height)<=2&&size.Width<=raw.Width&&size.Height<=raw.Height)
                    return raw.Clone(new Rectangle(Point.Empty,size),System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                return new Bitmap(raw);
            }
        }
    }
    void Replace(Bitmap next){
        var old=frame;frame=next;picker.Page=null;if(old!=null)old.Dispose();
    }
    async Task<Rectangle> AutoCrop(Size size){
        string result=await web.ExecuteScriptAsync(@"(()=>{
            let root=document.querySelector('.readerChapterContent,article[data-demo]');
            if(!root)return [];
            let b=root.getBoundingClientRect(), w=innerWidth,h=innerHeight;
            let x=Math.max(0,b.left),y=Math.max(0,b.top),r=Math.min(w,b.right),d=Math.min(h,b.bottom);
            if(document.querySelector('.wr_horizontalReader')){y=Math.max(y,54);d=Math.min(d,h-38)}
            return [x/w,y/h,r/w,d/h].map(v=>Math.round(v*10000))
        })()");
        string[] v=result.Trim('[',']').Split(',');
        if(v.Length==4){
            var rect=Rectangle.FromLTRB(int.Parse(v[0])*size.Width/10000,int.Parse(v[1])*size.Height/10000,
                int.Parse(v[2])*size.Width/10000,int.Parse(v[3])*size.Height/10000);
            if(rect.Width>120&&rect.Height>55)return Rectangle.Intersect(rect,new Rectangle(Point.Empty,size));
        }
        return new Rectangle(size.Width/10,size.Height/10,size.Width*8/10,size.Height*8/10);
    }
    static Rectangle Map(Rectangle r,Size from,Size to){
        return Rectangle.FromLTRB(r.Left*to.Width/from.Width,r.Top*to.Height/from.Height,r.Right*to.Width/from.Width,r.Bottom*to.Height/from.Height);
    }
    async void SelectArea(){await BeginReading(true);}
    async void EnterReading(){await BeginReading(false);}
    async Task BeginReading(bool selectArea){
        if(!ready||reading||busy||hidden||picker.Visible)return;
        if(!(IsDemo()||Official()&&web.Source.AbsolutePath.StartsWith("/web/reader/"))){
            Hint("请先在微信读书打开一本书，或点击「示例」试用透明阅读。");return;
        }
        busy=true;int id=++generation;
        try{
            var startSize=stage.ClientSize;
            var next=await CapturePage();
            if(id!=generation||startSize!=stage.ClientSize){next.Dispose();return;}
            Replace(next);
            var box=custom&&cropSize==frame.Size?crop:await AutoCrop(frame.Size);
            if(id!=generation||startSize!=stage.ClientSize)return;
            if(selectArea){
                picker.Page=frame;picker.Box=Map(box,frame.Size,stage.ClientSize);
                picker.Visible=true;picker.BringToFront();picker.Focus();
                foreach(var b in items)b.Visible=b==okay||b==cancel;
                Hint("拖动鼠标框住正文，双击选区或按 Enter 进入透明阅读。按 Esc 取消。");
            }else{crop=box;ShowInk();}
        }catch(Exception ex){if(id==generation)Report(ex);}
        finally{busy=false;}
    }
    void FinishCrop(bool accept){
        if(!picker.Visible)return;
        if(accept&&!picker.Valid){Hint("选区太小，请拖动鼠标重新框选。");return;}
        if(accept){
            crop=Map(picker.Box,picker.ClientSize,frame.Size);cropSize=frame.Size;custom=true;
        }
        picker.Visible=false;picker.Page=null;
        foreach(var b in items)b.Visible=b!=okay&&b!=cancel;
        Guide();
        if(accept)ShowInk();else Replace(null);
    }
    void ShowInk(){
        reading=true;pass=false;
        if(!placed){
            var start=Map(crop,frame.Size,stage.ClientSize);
            overlay.Location=stage.PointToScreen(start.Location);placed=true;
        }
        Register(true,false);
        Opacity=0;
        PaintInk();
        if(!testing&&reading){
            var missing=new System.Collections.Generic.List<string>();
            for(int i=0;i<keys.Length;i++)if(!registered.Contains(i))missing.Add("Alt + "+keys[i]);
            if(missing.Count>0)tray.ShowBalloonTip(3500,"部分快捷键被占用",string.Join("、",missing.ToArray())+"。双击托盘小鱼可返回。",ToolTipIcon.Info);
        }
    }
    void PaintInk(){
        if(!reading||hidden||frame==null)return;
        try{
            using(var ink=Ink.Extract(frame,crop,inkColor,strength,pass)){
                var area=Screen.FromPoint(overlay.Location).WorkingArea;
                double scale=Math.Min(zoom,Math.Min(area.Width/(double)ink.Width,area.Height/(double)ink.Height));
                if(!overlay.Visible)overlay.Show();
                overlay.PaintPage(ink,scale,pass);
            }
        }catch(Exception ex){Report(ex);}
    }
    async void Turn(int direction){await TurnPage(direction);}
    async Task TurnPage(int direction){
        if(!reading||hidden||busy||closing)return;
        busy=true;int id=generation;
        try{
            string script=@"(()=>{
                const dir=DIR, ratio=RATIO;
                if(document.querySelector('.wr_horizontalReader')){
                    const controls=[...document.querySelectorAll('.renderTarget_pager_button')];
                    let btn=controls.find(el=>el.textContent.trim()===(dir>0?'下一页':'上一页'));
                    if(!btn)return false;
                    btn.click();return true;
                }
                let el=document.querySelector('.readerChapterContent,article[data-demo]');
                while(el&&el!==document.body&&!(el.scrollHeight>el.clientHeight+4&&/auto|scroll/.test(getComputedStyle(el).overflowY)))el=el.parentElement;
                if(!el||el===document.body)el=document.scrollingElement;
                const old=el.scrollTop;
                const step=Math.round(Math.max(20,innerHeight*ratio*0.88)*devicePixelRatio)/devicePixelRatio;
                el.scrollTo({top:Math.max(0,old+dir*step),behavior:'instant'});
                return old!==el.scrollTop;
            })()".Replace("DIR",direction>0?"1":"-1").Replace("RATIO",crop.Height+"/"+frame.Height);
            var result=await web.ExecuteScriptAsync(script);
            if(id!=generation)return;
            if(result!="true"){RestorePage();Hint("已到页边界或网页需要操作，请在微信读书中继续。");return;}
            // Wait for the native page animation and any canvas redraw before refreshing the overlay.
            for(int n=0;n<2;n++){
                await Task.Delay(n==0?340:550);
                if(id!=generation)return;
                var next=await CapturePage();
                if(id!=generation||next.Size!=frame.Size){next.Dispose();if(id==generation)RestorePage();return;}
                Replace(next);PaintInk();
            }
        }catch(Exception ex){if(id==generation)Report(ex);}
        finally{busy=false;}
    }
    void Report(Exception ex){
        if(testing)throw new Exception("Overlay failed",ex);
        if(closing)return;
        RestorePage();Hint("无法更新透明窗口，请等页面加载后重试，或重新框选。");
    }
}


using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;
using Mode=TideGame.Mode;

sealed partial class TideWindow : GameWindow, IMiniGame {
    const int W=1040,H=724;
    const int Back=0,PauseKey=1,Reset=2,ContinueKey=3,Swap=4;
    static readonly Rectangle[] buttons={
        new Rectangle(16,16,110,43),new Rectangle(830,16,78,43),new Rectangle(918,16,105,43),
        new Rectangle(407,389,226,46),new Rectangle(23,659,204,54)
    };
    readonly Timer timer=new Timer{Interval=15};
    readonly Stopwatch time=new Stopwatch();
    readonly TideGame game;
    readonly Action leave;
    readonly bool testing;
    readonly string savePath;
    bool saved=true,saveFailed;
    double last,accumulator;
    int hot=-1;
    public TideWindow(Action back,bool test){
        testing=test;leave=back;
        game=new TideGame(test?new Random(57):new Random());
        savePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader","star-tide.txt");
        if(!testing){
            try{int value;if(int.TryParse(File.ReadAllText(savePath),out value))game.Best=Math.Max(0,value);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        Text="星潮弹珠    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;DoubleBuffered=true;KeyPreview=true;ImeMode=ImeMode.Disable;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-Ui.Px(74))/(float)H,(area.Width-42)/(float)W));
        ClientSize=new Size((int)(W*scale),(int)(H*scale));
        if(testing){Opacity=0;ShowInTaskbar=false;}
        BuildField();
        timer.Tick+=delegate{Frame();};
        Deactivate+=delegate{SuspendGame();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)SuspendGame();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    void Record(){
        if(testing||saved)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            File.WriteAllText(savePath,game.Best.ToString());saved=true;saveFailed=false;
        }catch(IOException){saveFailed=true;}catch(UnauthorizedAccessException){saveFailed=true;}
    }
    public void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!testing)Activate();Invalidate();
    }
    public void Conceal(){SuspendGame();Hide();}
    void SuspendGame(){
        game.Pause();timer.Stop();time.Stop();Record();Invalidate();
    }
    void RunTimer(){
        last=accumulator=0;time.Restart();
        if(!testing)timer.Start();
    }
    void Begin(int level,int carry){
        SuspendGame();game.Begin(level,carry);
        if(field!=null)field.Dispose();BuildField();Invalidate();
    }
    void Frame(){
        double now=time.Elapsed.TotalSeconds;
        accumulator+=Math.Min(.09,now-last);last=now;
        int best=game.Best;
        const double dt=1.0/180;
        while(accumulator>=dt){game.Step(dt);accumulator-=dt;}
        if(game.Best!=best)saved=false;
        if(game.State==Mode.Lost||game.State==Mode.Clear&&game.Sparks.Count==0){timer.Stop();Record();}
        Invalidate();
    }
    void Command(int key){
        if(key==Back){leave();return;}
        if(key==Reset){Begin(game.Level,game.BaseScore);return;}
        if(key==PauseKey||key==ContinueKey){
            if(game.State==Mode.Play)SuspendGame();
            else if(game.State==Mode.Pause){game.State=Mode.Play;RunTimer();}
            else if(key==ContinueKey&&game.State==Mode.Lost)Begin(game.Level,game.BaseScore);
            else if(key==ContinueKey&&game.State==Mode.Clear){
                if(game.Level==2)Begin(0,0);else Begin(game.Level+1,game.Score);
            }
        }
        if(key==Swap)game.Swap();
        Invalidate();
    }
    bool PanelVisible {get{return game.State!=Mode.Play&&game.State!=Mode.Ready;}}
    Point Logical(Point p){return new Point(p.X*W/Math.Max(1,ClientSize.Width),p.Y*H/Math.Max(1,ClientSize.Height));}
    int Hit(Point p){
        for(int i=0;i<buttons.Length;i++)if(buttons[i].Contains(p)&&(i!=ContinueKey||PanelVisible))return i;
        return -1;
    }
    bool Aim(Point p){
        if(PanelVisible||p.Y<=76||p.Y>=650)return false;
        double dx=p.X-TideGame.CX,dy=p.Y-TideGame.CY;
        if(dx*dx+dy*dy<144)return false;
        game.Aim=Math.Atan2(dy,dx);return true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);var p=Logical(e.Location);hot=Hit(p);
        Cursor=hot>=0?Cursors.Hand:Aim(p)?Cursors.Cross:Cursors.Default;
        if(!timer.Enabled)Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);Point p=Logical(e.Location);
        if(e.Button==MouseButtons.Right){Command(Swap);return;}
        if(e.Button!=MouseButtons.Left)return;
        int id=Hit(p);if(id>=0){Command(id);return;}
        if(Aim(p)&&game.CanFire){
            bool first=game.State==Mode.Ready;game.Fire();if(first)RunTimer();Invalidate();
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        int cmd=key==Keys.Escape?Back:key==Keys.Space?Swap:key==Keys.P?PauseKey:
            key==Keys.F2?Reset:key==Keys.Enter&&PanelVisible?ContinueKey:-1;
        if(cmd<0)return base.ProcessCmdKey(ref msg,key);
        if((msg.LParam.ToInt64()&0x40000000L)==0)Command(cmd);
        return true;
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){
            Record();timer.Dispose();if(field!=null)field.Dispose();
            foreach(var image in sprites)if(image!=null)image.Dispose();
        }
        base.Dispose(disposing);
    }
    static void Box(Graphics g,Rectangle r,Color color,Color line,int radius){
        using(var b=new SolidBrush(color))using(var p=new Pen(line,1.2f))using(var shape=Ui.Round(r,radius)){
            g.FillPath(b,shape);g.DrawPath(p,shape);
        }
    }
    void Button(Graphics g,int key,string label){
        var r=buttons[key];
        bool lit=key==ContinueKey;
        Box(g,r,lit?gold:hot==key?C(0x245074):C(0x132e48),hot==key?gold:C(0x355777),12);
        Txt(g,label,r.X+r.Width/2,r.Y+r.Height/2,16,lit?deep:ice,true);
    }
    void Hud(Graphics g){
        Button(g,Back,"‹  迷你游戏");
        Txt(g,"星潮弹珠",205,37,23,gold,true);
        Txt(g,"第 "+(game.Level+1)+" 关   "+TidePath.Names[game.Level],358,38,16,ice,true);
        Txt(g,"得分",482,37,14,dim);Txt(g,game.Score.ToString("N0"),558,36,22,gold,true,"Segoe UI");
        Txt(g,"最高",665,37,14,dim);Txt(g,game.Best.ToString("N0"),739,36,19,ice,true,"Segoe UI");
        Button(g,PauseKey,game.State==Mode.Pause?"继续":"暂停");Button(g,Reset,"重试本关");
        Line(g,0,75,W,75,C(0x6e6547),2);Line(g,0,651,W,651,C(0x6e6547),2);
        Box(g,buttons[Swap],hot==Swap?C(0x215071):C(0x102942),C(0x355777),14);
        DrawGem(g,new PointF(54,686),game.Current,19);Txt(g,"⇄",92,685,21,gold,true,"Segoe UI Symbol");
        DrawGem(g,new PointF(129,686),game.Next,16);Txt(g,"换珠",185,685,15,ice,true);
        string hint=game.State==Mode.Ready?"移动鼠标瞄准，点击左键发出第一颗弹珠":
            game.Remaining<325&&game.Balls.Count>0?"珠链即将进入红色漩涡！":game.Slow>0?"星潮减速   "+game.Slow.ToString("0.0")+" 秒":
            "同色三连消除   ·   四连或连锁触发减速";
        Txt(g,hint,513,674,16,game.Remaining<325?C(0xff9474):gold,true);
        Txt(g,"左键发射     右键 / 空格换珠     P 暂停     Esc 返回",513,700,14,dim);
        Txt(g,"剩余",802,684,14,dim);Txt(g,game.Balls.Count.ToString(),848,684,22,ice,true,"Segoe UI");
        Txt(g,"安全距离",945,671,13,dim);
        Box(g,new Rectangle(883,688,126,9),C(0x233a52),C(0x233a52),4);
        int width=(int)(126*Math.Max(0,Math.Min(1,game.Remaining/1500)));
        if(width>0)Line(g,886,692,886+width*119f/126,692,game.Remaining<325?C(0xff5e56):C(0x56dcc7),7);
        if(saveFailed)Txt(g,"本次纪录未保存",730,59,11,gold);
        if(!PanelVisible)return;
        using(var b=new SolidBrush(C(0x040c21,110)))g.FillRectangle(b,0,76,W,574);
        Box(g,new Rectangle(312,253,416,219),C(0x0b1d35,248),C(0x988056),22);
        bool pause=game.State==Mode.Pause,lost=game.State==Mode.Lost,lastLevel=game.Level==2;
        Txt(g,pause?"已暂停":lost?"弹珠进入了漩涡":lastLevel?"星潮之旅完成":"本关已清空",520,303,26,gold,true);
        Txt(g,pause?"按 P 或点击下方按钮继续":lost?"当前得分  "+game.Score+"   ·   可从本关重新开始":"过关奖励  +"+1000*(game.Level+1)+"     总分  "+game.Score,520,352,16,ice);
        Button(g,ContinueKey,pause?"继续游戏":lost?"再试一次":lastLevel?"再玩一轮":"进入下一关");
    }
    void Particles(Graphics g){
        foreach(var burst in game.Sparks){
            float u=(float)(burst.Age/.65),x=burst.Point.X,y=burst.Point.Y;
            var tintColor=C(tint[burst.Hue],(int)(250*(1-u)));
            if(u<.52)Ring(g,x,y,15+39*u,tintColor,3-4*u);
            for(int j=0;j<8;j++){
                double a=2*Math.PI*j/8+.21,d=11+(1-(1-u)*(1-u))*(j%2==0?45:32);
                Star(g,x+(float)(Math.Cos(a)*d),y+(float)(Math.Sin(a)*d+u*u*18),6*(1-u),tintColor);
            }
            if(burst.Value>0){
                string s="+"+burst.Value+(burst.Combo>1?"  ×"+burst.Combo+" 连锁":"");
                Txt(g,s,x,Math.Max(93,y-33-u*45),19,C(0xffea9b,(int)(255*(1-u*u))),true);
            }
        }
    }
    protected override void Render(Graphics g){
        g.DrawImageUnscaled(field,0,0);g.ScaleTransform(ClientSize.Width/(float)W,ClientSize.Height/(float)H);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.InterpolationMode=InterpolationMode.Bilinear;
        var clip=g.Save();g.SetClip(new Rectangle(0,76,W,574));
        Portal(g);
        for(int i=0;i<game.Balls.Count;i++)DrawGem(g,game.Position(i),game.Balls[i].Color);
        Cannon(g);
        if(game.Flight>=0){
            Glow(g,game.Shot.X,game.Shot.Y,31,C(tint[game.Flight],182));
            DrawGem(g,game.Shot,game.Flight);
        }
        Particles(g);g.Restore(clip);
        Hud(g);
    }
}

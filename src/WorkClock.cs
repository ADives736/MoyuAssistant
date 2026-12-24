using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Launcher {
    WorkClock workClock;
    bool inClock;
    static void ClockIcon(Graphics g){
        using(var shape=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,61),Color.FromArgb(31,195,163),Color.FromArgb(5,110,100)))
            g.FillPath(b,shape);
        g.FillEllipse(Brushes.White,9,9,42,42);
        using(var p=new Pen(Navy,3.4f)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawLine(p,30,17,30,30);g.DrawLine(p,30,30,40,35);
        }
        g.FillEllipse(Brushes.Coral,26,26,8,8);
        g.FillEllipse(Brushes.Gold,36,36,22,22);
        LabelAt(g,"¥",Navy,15,47,47,"Segoe UI",true);
    }
    void OpenClock(){
        if(workClock==null){
            var root=testing?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader");
            workClock=new WorkClock(ClientSize,Path.Combine(root,"clock.dat"),GoDesktop);
            workClock.Hide();
            Controls.Add(workClock);
        }
        PresentPanel(PanelKind.Clock,true);
    }
    void RevealPanel(){Show();WindowState=FormWindowState.Normal;if(!testing)Activate();}
    void LeaveClock(){
        if(!inClock)return;
        inClock=false;workClock.CancelEdit();workClock.Hide();Text="摸鱼助手";
    }
}

sealed partial class WorkClock : UserControl {
    static readonly Color Dark=Color.FromArgb(17,61,62),Muted=Color.FromArgb(71,109,110),
        Teal=Color.FromArgb(7,126,109),Mint=Color.FromArgb(188,246,220),Paper=Color.FromArgb(244,249,247);
    readonly Action home;
    readonly string path;
    readonly Timer pulse=new Timer{Interval=1000};
    WorkShift config;
    string notice;
    bool editing,drag;
    int hover=-1,down=-1;
    Point anchor;
    readonly float scale;
    static readonly Rectangle[] hits={
        new Rectangle(11,12,80,42),new Rectangle(301,12,78,42),
        new Rectangle(268,436,91,45),new Rectangle(22,611,346,54)
    };
    public WorkClock(Size size,string file,Action goBack){
        path=file;home=goBack;AutoScaleMode=AutoScaleMode.None;Size=size;scale=Width/390f;
        DoubleBuffered=true;BackColor=Paper;TabStop=true;
        try{config=WorkShift.Read(file);}
        catch(Exception){config=new WorkShift();notice="无法读取原设置，当前使用默认班次。";}
        BuildEditor();
        pulse.Tick+=delegate{Invalidate();};
        VisibleChanged+=delegate{pulse.Enabled=Visible&&!editing;Invalidate();};
        pulse.Start();
    }
    protected override void Dispose(bool disposing){if(disposing)pulse.Dispose();base.Dispose(disposing);}
    public void Back(){if(editing)CancelEdit();else home();}
    static void Box(Graphics g,Color color,int x,int y,int w,int h,int radius){
        using(var b=new SolidBrush(color))using(var shape=Ui.Round(new Rectangle(x,y,w,h),radius))g.FillPath(b,shape);
    }
    static void TextAt(Graphics g,string text,Color color,float size,int x,int y,bool bold=false,bool center=false,string face="Microsoft YaHei UI"){
        using(var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,f,b,x,y,fmt);
    }
    static string Duration(int seconds){return String.Format("{0:00}:{1:00}:{2:00}",seconds/3600,seconds/60%60,seconds%60);}
    static string Money(decimal n){return "¥ "+Math.Round(n,2,MidpointRounding.AwayFromZero).ToString("N2",WorkShift.Inv);}
    static PointF Dial(double angle,int radius){
        double a=angle*Math.PI/180;
        return new PointF(195+(float)(radius*Math.Cos(a)),247+(float)(radius*Math.Sin(a)));
    }
    static void DrawDial(Graphics g,WorkShift.Snapshot s){
        bool off=s.Status==WorkShift.Period.Off;
        bool done=s.Status==WorkShift.Period.After;
        var color=s.Status==WorkShift.Period.Break?Color.FromArgb(215,113,46):Teal;
        using(var p=new Pen(Color.FromArgb(202,229,220),13)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawArc(p,72,124,246,246,135,270);
            if(s.Fraction>0){
                p.Color=color;g.DrawArc(p,72,124,246,246,135,(float)s.Fraction*270);
            }
        }
        using(var p=new Pen(Color.FromArgb(120,Muted),1.4f)){
            for(int i=0;i<=36;i++){
                var a=135+i*7.5;
                g.DrawLine(p,Dial(a,138),Dial(a,i%6==0?146:142));
            }
        }
        var spot=Dial(135+270*s.Fraction,123);
        using(var b=new SolidBrush(color))g.FillEllipse(b,spot.X-9,spot.Y-9,18,18);
        g.FillEllipse(Brushes.White,spot.X-5,spot.Y-5,10,10);
        TextAt(g,off?"今日休息":done?"已下班":"距离下班",color,16,195,187,true,true);
        if(off||done)TextAt(g,off?"休息日":"辛苦了",Dark,35,195,237,true,true);
        else TextAt(g,Duration(s.Left),Dark,46,195,235,true,true,"Consolas");
        string label=off?"今天没有排班":done?"今天的工作已结束":s.Status==WorkShift.Period.Break?"休息中 · 暂停计薪":
            s.Status==WorkShift.Period.Before?"还没上班":"计薪进度  "+(Math.Floor(s.Fraction*1000)/10).ToString("0.0")+"%";
        TextAt(g,label,Muted,13,195,282,false,true);
        Ui.Logo(g,178,327,34);
    }
    void Dashboard(Graphics g,DateTime t){
        var s=config.At(t);
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,410),Color.FromArgb(214,244,234),Paper))
            g.FillRectangle(b,0,0,391,410);
        if(hover==0||hover==1){var r=hits[hover];Box(g,Color.FromArgb(140,Color.White),r.X,r.Y,r.Width,r.Height,15);}
        TextAt(g,"‹  桌面",Teal,15,50,32,true,true);
        TextAt(g,"摸鱼时钟",Dark,18,195,32,true,true);
        TextAt(g,"设置",Teal,15,340,32,true,true);
        string date=t.ToString("M月d日")+"   星期"+"日一二三四五六"[(int)t.DayOfWeek]+"     "+t.ToString("HH:mm:ss");
        TextAt(g,date,Muted,14,195,76,false,true);
        DrawDial(g,s);
        bool night=config.End<config.Start;
        string rest=config.HasBreak?WorkShift.Time(config.BreakStart)+" – "+WorkShift.Time(config.BreakEnd):"不扣除";
        for(int i=0;i<3;i++){
            int x=72+i*123;
            TextAt(g,new[]{"上班","休息",night?"次日下班":"下班"}[i],Muted,12,x,381,false,true);
            TextAt(g,new[]{WorkShift.Time(config.Start),rest,WorkShift.Time(config.End)}[i],Dark,i==1?14:17,x,404,true,true);
        }
        using(var p=new Pen(Color.FromArgb(203,225,218))){
            g.DrawLine(p,130,377,130,411);g.DrawLine(p,260,377,260,411);
        }
        using(var path=Ui.Round(new Rectangle(22,436,346,157),22))
        using(var b=new LinearGradientBrush(new Point(22,436),new Point(368,593),Color.FromArgb(8,80,77),Color.FromArgb(10,134,109))){
            g.FillPath(b,path);
            var state=g.Save();g.SetClip(path);
            using(var pen=new Pen(Color.FromArgb(27,224,255,237),1.25f))
                for(int j=0;j<12;j++)g.DrawBezier(pen,161,612+j*5,287,596-j*5,304,496-j*3,396,480-j*4);
            g.Restore(state);
        }
        bool blank=config.Salary==0;
        string caption=night?s.Day.ToString("M月d日")+" 夜班 · 估算":"今日已赚 · 估算";
        TextAt(g,caption,Mint,14,41,463,true);
        if(!blank)TextAt(g,config.Masked?"显示金额":"隐藏金额",Color.White,12,319,463,false,true);
        string amount=blank?"尚未设置工资":config.Masked?"¥ ••••••":Money(s.Earned);
        TextAt(g,amount,Color.White,blank?25:amount.Length>14?27:35,39,506,true,false,blank?"Microsoft YaHei UI":"Segoe UI");
        string first="已计薪  "+Duration(s.Paid);
        string second=blank?"填写工资后，将按已计薪时长实时估算。":
            config.Masked?"金额已隐藏":s.Status==WorkShift.Period.Off?"休息日不计薪":
            (config.Basis==WorkShift.Pay.Monthly?"月薪 ÷ "+config.Days.ToString("0.##")+" 天":
            config.Basis==WorkShift.Pay.Daily?"日薪":"时薪 × "+(s.Total/3600m).ToString("0.##")+" 小时")
            +"  ·  全班 "+Money(s.Full);
        TextAt(g,first,Color.White,14,42,549);
        TextAt(g,second,Mint,12,42,573);
        Box(g,hover==3?Dark:Teal,22,611,346,50,16);
        TextAt(g,blank?"设置工资与班次":"调整工资与班次",Color.White,16,195,636,true,true);
        TextAt(g,notice??"仅在本机计算  ·  设置加密保存",notice==null?Muted:Color.Firebrick,12,195,679,false,true);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);PaintClock(e.Graphics);
    }
    public void PaintClock(Graphics g){
        g.ScaleTransform(Width/390f,Height/700f);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        if(editing)PaintEditor(g);else Dashboard(g,DateTime.Now);
    }
    int Hit(Point p){
        if(editing)return -1;
        for(int i=0;i<hits.Length;i++){
            if(i==2&&config.Salary==0)continue;
            if(hits[i].Contains(p.X*390/Width,p.Y*700/Height))return i;
        }
        return -1;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        down=Hit(e.Location);anchor=e.Location;drag=down<0;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(drag&&e.Button==MouseButtons.Left){
            var m=MousePosition;FindForm().Location=new Point(m.X-anchor.X,m.Y-anchor.Y);return;
        }
        int id=Hit(e.Location);if(id==hover)return;
        hover=id;Cursor=id>=0?Cursors.Hand:Cursors.Default;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);drag=false;int id=down;down=-1;
        if(id<0||id!=Hit(e.Location)||e.Button!=MouseButtons.Left)return;
        if(id==0)Back();
        if(id==1||id==3)Edit();
        if(id==2){
            config.Masked=!config.Masked;
            try{config.Save(path);notice=null;}catch(Exception){notice="显示偏好未保存，本次仍有效。";}
            Invalidate();
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Enter){if(editing)Commit();else Edit();return true;}
        if(key==Keys.Escape){Back();return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}

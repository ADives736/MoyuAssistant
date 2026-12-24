using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

sealed partial class WorkClock {
    readonly TextBox start=new TextBox(),end=new TextBox(),restStart=new TextBox(),restEnd=new TextBox(),
        money=new TextBox(),days=new TextBox();
    readonly CheckBox deduct=new CheckBox(),showMoney=new CheckBox();
    readonly CheckBox[] weekdays=new CheckBox[7];
    readonly ComboBox basis=new ComboBox();
    string error;
    int Px(int i){return (int)Math.Round(i*scale);}
    void Field(Control c,int x,int y,int w,int h,int fontSize=15){
        c.Font=new Font("Microsoft YaHei UI",Px(fontSize),FontStyle.Regular,GraphicsUnit.Pixel);
        c.ForeColor=Dark;c.Bounds=new Rectangle(Px(x),Px(y),Px(w),Px(h));
        c.Visible=false;Controls.Add(c);
    }
    void Input(TextBox c,int x,int y,int width,string name){
        c.TextAlign=HorizontalAlignment.Center;c.AccessibleName=name;
        c.MaxLength=32;
        c.BorderStyle=BorderStyle.FixedSingle;
        Field(c,x,y,width,31,17);
    }
    void BuildEditor(){
        var cancel=new Chip("取消",CancelEdit);Field(cancel,15,13,68,37);
        basis.DropDownStyle=ComboBoxStyle.DropDownList;basis.AccessibleName="计薪方式";
        basis.Items.AddRange(new[]{"月薪","日薪","时薪"});
        Field(basis,35,111,86,32);
        Input(money,132,110,145,"工资金额，单位元");
        showMoney.Text="显示";showMoney.BackColor=Color.White;Field(showMoney,286,110,66,31,13);
        showMoney.CheckedChanged+=delegate{money.UseSystemPasswordChar=!showMoney.Checked;};
        Input(days,242,156,111,"月计薪天数");
        basis.SelectedIndexChanged+=delegate{days.Enabled=basis.SelectedIndex==0;Invalidate();};
        Input(start,35,287,138,"上班时间");Input(end,217,287,137,"下班时间");
        deduct.Text="扣除休息时间";Field(deduct,34,328,170,28,14);deduct.BackColor=Color.White;
        deduct.CheckedChanged+=delegate{restStart.Enabled=restEnd.Enabled=deduct.Checked;};
        Input(restStart,35,363,138,"休息开始");Input(restEnd,217,363,137,"休息结束");
        for(int i=0;i<7;i++){
            var c=weekdays[i]=new CheckBox{Appearance=Appearance.Button,FlatStyle=FlatStyle.Flat,
                TextAlign=ContentAlignment.MiddleCenter,Text="一二三四五六日"[i].ToString(),BackColor=Paper,Cursor=Cursors.Hand};
            c.FlatAppearance.BorderSize=0;c.FlatAppearance.CheckedBackColor=Teal;
            c.CheckedChanged+=delegate{c.ForeColor=c.Checked?Color.White:Dark;};
            Field(c,34+i*47,496,40,37);
        }
        var save=new Chip("保存设置",Commit){Primary=true};Field(save,22,609,346,50,16);
    }
    void PaintEditor(Graphics g){
        TextAt(g,"工资与班次",Dark,18,195,32,true,true);
        Box(g,Color.White,20,68,350,165,18);
        TextAt(g,"工资金额（元）",Dark,14,35,89,true);
        TextAt(g,"选填",Muted,12,317,89);
        TextAt(g,"月计薪天数",days.Enabled?Dark:Muted,14,35,171);
        TextAt(g,basis.SelectedIndex==0?"当班工资 = 月薪 ÷ 月计薪天数":basis.SelectedIndex==1?"每个工作日按一份日薪估算":"按时薪和实际计薪时长估算",Muted,13,35,208);
        Box(g,Color.White,20,244,350,192,18);
        TextAt(g,"上班时间",Dark,14,35,266,true);TextAt(g,"下班时间",Dark,14,217,266,true);
        TextAt(g,"—",Muted,15,195,301,false,true);TextAt(g,"—",Muted,15,195,377,false,true);
        TextAt(g,"使用 24 小时制，下班早于上班则按跨夜班计算。",Muted,12,35,414);
        Box(g,Color.White,20,449,350,109,18);
        TextAt(g,"每周工作日",Dark,14,35,472,true);
        TextAt(g,"按班次开始日",Muted,12,310,472,false,true);
        TextAt(g,error??"工资按计薪时间占比累计，休息时暂停。",error==null?Muted:Color.Firebrick,12,195,583,false,true);
        TextAt(g,"设置仅保存在当前 Windows 账户中",Muted,12,195,680,false,true);
    }
    void Edit(){
        editing=true;pulse.Stop();error=null;hover=down=-1;Cursor=Cursors.Default;
        MoneyReset();
        days.Text=config.Days.ToString("0.##",WorkShift.Inv);
        basis.SelectedIndex=(int)config.Basis;
        start.Text=WorkShift.Time(config.Start);end.Text=WorkShift.Time(config.End);
        restStart.Text=WorkShift.Time(config.BreakStart);restEnd.Text=WorkShift.Time(config.BreakEnd);
        deduct.Checked=config.HasBreak;restStart.Enabled=restEnd.Enabled=deduct.Checked;
        for(int i=0;i<7;i++)weekdays[i].Checked=(config.Week&(1<<i))!=0;
        foreach(Control c in Controls)c.Visible=true;
        money.Focus();money.SelectAll();Invalidate();
    }
    void MoneyReset(){
        showMoney.Checked=false;money.UseSystemPasswordChar=true;
        money.Text=config.Salary==0?"":config.Salary.ToString("0.##",WorkShift.Inv);
    }
    public void CancelEdit(){
        editing=false;
        foreach(Control c in Controls)c.Visible=false;
        money.Clear();showMoney.Checked=false;
        pulse.Enabled=Visible;Focus();Invalidate();
    }
    static bool ParseTime(TextBox c,out int minute){
        DateTime t;
        bool ok=DateTime.TryParseExact(c.Text.Trim().Replace('：',':'),new[]{"HH:mm","H:mm","HHmm"},WorkShift.Inv,DateTimeStyles.None,out t);
        minute=t.Hour*60+t.Minute;return ok;
    }
    static bool Number(TextBox c,out decimal value){
        return decimal.TryParse(c.Text.Trim(),NumberStyles.AllowDecimalPoint,WorkShift.Inv,out value);
    }
    void Warn(string msg){error=msg;Invalidate();}
    void Commit(){
        var next=new WorkShift{Basis=(WorkShift.Pay)basis.SelectedIndex,Week=0,HasBreak=deduct.Checked,Masked=config.Masked,
            Days=config.Days,BreakStart=config.BreakStart,BreakEnd=config.BreakEnd};
        for(int i=0;i<7;i++)if(weekdays[i].Checked)next.Week|=1<<i;
        if(!ParseTime(start,out next.Start)||!ParseTime(end,out next.End)||
            next.HasBreak&&(!ParseTime(restStart,out next.BreakStart)||!ParseTime(restEnd,out next.BreakEnd))){
            Warn("请输入上班、下班和休息时间，如 09:00。");return;
        }
        if(!String.IsNullOrWhiteSpace(money.Text)&&!Number(money,out next.Salary)){Warn("请填写金额数字，如 8000 或 50.50。");return;}
        if(next.Basis==WorkShift.Pay.Monthly&&!Number(days,out next.Days)){Warn("请填写月计薪天数，如 21.75。");return;}
        string validation=next.Error();
        if(validation!=null){Warn(validation);return;}
        try{next.Save(path);}
        catch(Exception){Warn("未能加密保存，请检查本机目录权限后重试。");return;}
        config=next;notice=null;CancelEdit();
    }
}

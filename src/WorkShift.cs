using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

sealed class WorkShift {
    public enum Pay {Monthly,Daily,Hourly}
    public enum Period {Off,Before,Working,Break,After}
    public int Start=540,End=1080,BreakStart=720,BreakEnd=780,Week=31;
    public bool HasBreak=true,Masked;
    public decimal Salary,Days=21.75m;
    public Pay Basis=Pay.Monthly;
    public static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    public sealed class Snapshot {
        public Period Status;
        public DateTime Day;
        public int Paid,Left,Total;
        public decimal Earned,Full;
        public double Fraction{get{return Paid/(double)Total;}}
    }
    int Offset(int minute){return (minute-Start+1440)%1440;}
    bool Workday(DateTime day){return (Week&(1<<(((int)day.DayOfWeek+6)%7)))!=0;}
    public static string Time(int minute){return (minute/60).ToString("00")+":"+(minute%60).ToString("00");}
    public string Error(){
        foreach(int minute in new[]{Start,End,BreakStart,BreakEnd})
            if(minute<0||minute>=1440)return "请输入 24 小时制时间，如 09:00。";
        if(Start==End)return "上下班时间不能相同。";
        if(HasBreak&&(Offset(BreakStart)>=Offset(BreakEnd)||Offset(BreakEnd)>Offset(End)||
            Offset(BreakEnd)-Offset(BreakStart)>=Offset(End)))return "休息时段须在班次内，并保留计薪时间。";
        if(Week<=0||Week>127)return "请至少选择一个工作日。";
        if(!Enum.IsDefined(typeof(Pay),Basis)||Salary<0||Salary>99999999m||Salary!=decimal.Round(Salary,2))
            return "工资可留空，或填 0 到 99999999 元，最多两位小数。";
        if(Days<1||Days>31||Days!=decimal.Round(Days,2))return "月计薪天数请填 1 到 31，最多两位小数。";
        return null;
    }
    public Snapshot At(DateTime now){
        // The weekday belongs to the shift start, including overnight shifts.
        DateTime day=now.Date;
        int second=now.Hour*3600+now.Minute*60+now.Second;
        // Retain the settled overnight total until the next scheduled start time.
        if(End<Start&&second<Start*60&&Workday(day.AddDays(-1))){
            day=day.AddDays(-1);second+=86400;
        }
        int elapsed=second-Start*60,length=Offset(End)*60;
        int a=HasBreak?Offset(BreakStart)*60:0,b=HasBreak?Offset(BreakEnd)*60:0;
        var s=new Snapshot{Day=day,Total=length-(b-a)};
        if(!Workday(day)){s.Status=Period.Off;return s;}
        s.Status=elapsed<0?Period.Before:elapsed>=length?Period.After:
            elapsed>=a&&elapsed<b?Period.Break:Period.Working;
        s.Left=Math.Max(0,length-elapsed);
        s.Paid=Math.Max(0,Math.Min(length,elapsed))-Math.Max(0,Math.Min(b,elapsed)-a);
        s.Full=Basis==Pay.Monthly?Salary/Days:Basis==Pay.Daily?Salary:Salary*s.Total/3600m;
        s.Earned=s.Full*s.Paid/s.Total;
        return s;
    }
    public void Save(string path){
        if(Error()!=null)throw new InvalidDataException(Error());
        var text=String.Join("|","1",Start,End,BreakStart,BreakEnd,Week,HasBreak,Masked,(int)Basis,Salary.ToString(Inv),Days.ToString(Inv));
        byte[] data=ProtectedData.Protect(Encoding.UTF8.GetBytes(text),null,DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string next=path+".new";
        File.WriteAllBytes(next,data);
        if(File.Exists(path))File.Replace(next,path,null);else File.Move(next,path);
    }
    public static WorkShift Read(string path){
        if(!File.Exists(path))return new WorkShift();
        string[] p=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)).Split('|');
        if(p.Length!=11||p[0]!="1")throw new InvalidDataException();
        var shift=new WorkShift{
            Start=int.Parse(p[1]),End=int.Parse(p[2]),BreakStart=int.Parse(p[3]),BreakEnd=int.Parse(p[4]),
            Week=int.Parse(p[5]),HasBreak=bool.Parse(p[6]),Masked=bool.Parse(p[7]),Basis=(Pay)int.Parse(p[8]),
            Salary=decimal.Parse(p[9],Inv),Days=decimal.Parse(p[10],Inv)
        };
        if(shift.Error()!=null)throw new InvalidDataException();
        return shift;
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;

sealed class TidePath {
    public static readonly string[] Names={"月牙湾","双星峡","极光港"};
    static readonly int[][] Knots={
        new[]{68,413, 80,241, 192,145, 468,128, 794,134, 946,224, 957,431, 847,571,
            640,595, 320,596, 186,535, 167,385, 256,267, 432,235, 656,246, 774,324, 752,438, 649,488},
        new[]{642,332, 628,490, 751,592, 907,554, 952,405, 929,248, 812,134, 662,154, 515,226, 341,144, 184,148, 83,288, 98,476,
            226,594, 369,533, 319,393, 252,310, 180,368, 224,466},
        new[]{72,251, 177,141, 420,135, 676,134, 888,150, 967,239, 873,336, 971,480, 869,585,
            600,601, 357,594, 155,577, 74,460, 200,297, 355,245, 609,235, 754,317, 697,478, 511,500, 366,442}
    };
    public readonly PointF[] Points;
    public int Length {get{return Points.Length-1;}}
    static float Curve(float a,float b,float c,float d,float t){
        return .5f*(2*b+t*(c-a+t*(2*a-5*b+4*c-d+t*(3*b-3*c+d-a))));
    }
    // Resample the smooth spline at unit arc length, so speed is independent of curve density.
    public TidePath(int level){
        var k=Knots[level];var pts=new List<PointF>();var prev=new PointF(k[0],k[1]);
        pts.Add(prev);
        double length=0;
        for(int i=0;i+2<k.Length;i+=2){
            int a=Math.Max(0,i-2),d=Math.Min(k.Length-2,i+4);
            for(int j=1;j<=128;j++){
                float t=j/128f;
                var p=new PointF(Curve(k[a],k[i],k[i+2],k[d],t),Curve(k[a+1],k[i+1],k[i+3],k[d+1],t));
                double dx=p.X-prev.X,dy=p.Y-prev.Y,n=Math.Sqrt(dx*dx+dy*dy);
                while(n>0&&pts.Count<=length+n){
                    double f=(pts.Count-length)/n;
                    pts.Add(new PointF((float)(prev.X+dx*f),(float)(prev.Y+dy*f)));
                }
                length+=n;prev=p;
            }
        }
        Points=pts.ToArray();
    }
    public PointF At(double s){
        if(s<=0)return Points[0];if(s>=Length)return Points[Length];
        int i=(int)s;float t=(float)(s-i);
        var a=Points[i];var b=Points[i+1];
        return new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);
    }
}

sealed class TideGame {
    public const int CX=520,CY=365,Pitch=35;
    public enum Mode {Ready,Play,Pause,Clear,Lost}
    public sealed class Orb {
        public int Color;
        public double S;
        public PointF Before;
        public Orb(int color,double distance){Color=color;S=distance;}
    }
    public sealed class Burst {
        public PointF Point;
        public int Hue,Value,Combo;
        public double Age;
    }
    public readonly List<Orb> Balls=new List<Orb>();
    public readonly List<Burst> Sparks=new List<Burst>();
    public TidePath Path;
    public int Level,Score,BaseScore,Best,Current,Next,Combo;
    public Mode State;
    public double Aim,Slow,Recoil,Clock;
    public PointF Shot;
    public int Flight=-1;
    int insert=-1,join=-1;
    double slide,dx,dy;
    readonly Random rng;
    public bool CanFire {get{return (State==Mode.Ready||State==Mode.Play)&&insert<0&&join<0&&Flight<0;}}
    public double Remaining {get{return Balls.Count==0?Path.Length:Path.Length-Balls[Balls.Count-1].S;}}
    public TideGame(Random random){rng=random;Begin(0,0);}
    public void Begin(int level,int score){
        Path=new TidePath(level);Level=level;BaseScore=Score=score;
        Balls.Clear();Sparks.Clear();Combo=0;insert=join=Flight=-1;slide=Recoil=Slow=Clock=0;
        int n=new[]{34,38,54}[level],colors=level==0?4:5;
        for(int i=0;i<n;i++){
            int hue=rng.Next(colors);
            if(i>=2&&Balls[i-1].Color==Balls[i-2].Color){
                if(hue==Balls[i-1].Color)hue=(hue+1+rng.Next(colors-1))%colors;
            }else if(i>0&&rng.Next(3)==0)hue=Balls[i-1].Color;
            Balls.Add(new Orb(hue,26+i*Pitch));
        }
        State=Mode.Ready;Aim=-Math.PI*.64;
        // Offer a useful opening shot.
        Current=Balls[n/2].Color;
        for(int i=1;i<n;i++)if(Balls[i].Color==Balls[i-1].Color){
            Current=Balls[i].Color;var pos=Position(i);
            Aim=Math.Atan2(pos.Y-CY,pos.X-CX);break;
        }
        Next=Pick(Current);
    }
    public PointF Position(int i){
        var b=Balls[i];var p=Path.At(b.S);
        if(insert<0)return p;
        float t=(float)(slide*slide);
        return new PointF(p.X+(b.Before.X-p.X)*t,p.Y+(b.Before.Y-p.Y)*t);
    }
    int Pick(int avoid){
        int chosen=Balls[rng.Next(Balls.Count)].Color;
        for(int i=0;i<8&&chosen==avoid;i++)chosen=Balls[rng.Next(Balls.Count)].Color;
        return chosen;
    }
    void RefreshAmmo(){
        if(Balls.Count==0)return;
        if(!Balls.Exists(b=>b.Color==Current))Current=Pick(-1);
        if(!Balls.Exists(b=>b.Color==Next))Next=Pick(Current);
    }
    public void Swap(){
        if(State!=Mode.Play&&State!=Mode.Ready)return;
        int t=Current;Current=Next;Next=t;
    }
    public void Pause(){if(State==Mode.Play)State=Mode.Pause;}
    public void Fire(){
        if(!CanFire)return;
        State=Mode.Play;dx=Math.Cos(Aim);dy=Math.Sin(Aim);
        Flight=Current;Current=Next;Next=Pick(Current);Recoil=.14;
        Shot=new PointF((float)(CX+dx*48),(float)(CY+dy*48));
    }
    public double Sight(){
        double vx=Math.Cos(Aim),vy=Math.Sin(Aim),d=570;
        for(int i=0;i<Balls.Count;i++){
            var p=Position(i);double x=p.X-CX,y=p.Y-CY,t=x*vx+y*vy,cross=x*vy-y*vx;
            if(t>0&&Math.Abs(cross)<34)d=Math.Min(d,t-Math.Sqrt(34*34-cross*cross));
        }
        return d;
    }
    void Impact(int index,PointF p){
        var b=Balls[index];var a=Path.At(b.S-2);var c=Path.At(b.S+2);
        bool ahead=(Shot.X-p.X)*(c.X-a.X)+(Shot.Y-p.Y)*(c.Y-a.Y)>0;
        for(int j=0;j<Balls.Count;j++)Balls[j].Before=Position(j);
        insert=index+(ahead?1:0);slide=1;Combo=1;
        double s=insert==0?b.S:Balls[insert-1].S+Pitch;
        Balls.Insert(insert,new Orb(Flight,s){Before=Shot});
        for(int j=insert+1;j<Balls.Count;j++)Balls[j].S+=Pitch;
        Flight=-1;
    }
    void Resolve(int at){
        int left=at,right=at,color=Balls[at].Color;
        while(left>0&&Balls[left-1].Color==color)left--;
        while(right+1<Balls.Count&&Balls[right+1].Color==color)right++;
        int count=right-left+1;
        if(count<3){Combo=0;RefreshAmmo();return;}
        int value=100*count*Combo;
        Score+=value;Best=Math.Max(Best,Score);
        for(int j=left;j<=right;j++)
            Sparks.Add(new Burst{Hue=color,Point=Position(j),Value=j==at?value:0,Combo=Combo});
        if(count>=4||Combo>=2)Slow=4;
        Balls.RemoveRange(left,count);
        if(Balls.Count==0){
            State=Mode.Clear;Score+=1000*(Level+1);Best=Math.Max(Best,Score);return;
        }
        if(left>0&&left<Balls.Count)join=left;
        RefreshAmmo();
    }
    void CloseGap(double dt){
        var rear=Balls[join-1];var front=Balls[join];
        bool pull=rear.Color==front.Color;
        double gap=front.S-rear.S-Pitch;
        double move=Math.Min(gap,dt*680);
        if(pull){
            for(int i=join;i<Balls.Count;i++)Balls[i].S-=move;
        }else for(int i=0;i<join;i++)Balls[i].S+=move;
        if(gap<=move+.001){
            int at=join;join=-1;
            if(pull){Combo++;Resolve(at);}
        }
    }
    public void Step(double dt){
        if(State==Mode.Pause||State==Mode.Lost)return;
        Clock+=dt;
        for(int i=Sparks.Count-1;i>=0;i--){Sparks[i].Age+=dt;if(Sparks[i].Age>.65)Sparks.RemoveAt(i);}
        if(State!=Mode.Play)return;
        Slow=Math.Max(0,Slow-dt);Recoil=Math.Max(0,Recoil-dt);
        if(insert>=0){
            slide-=dt/.095;
            if(slide<=0){int at=insert;insert=-1;Resolve(at);}
        }else if(join>=0)CloseGap(dt);
        else{
            double speed=(Level==0?24:Level==1?27:39)*(Slow>0?.36:1);
            foreach(var ball in Balls)ball.S+=dt*speed;
            if(Flight>=0){
                Shot=new PointF(Shot.X+(float)(dx*dt*990),Shot.Y+(float)(dy*dt*990));
                int hit=-1;double best=34*34;
                for(int i=0;i<Balls.Count;i++){
                    var p=Position(i);double x=Shot.X-p.X,y=Shot.Y-p.Y,dist=x*x+y*y;
                    if(dist<best){best=dist;hit=i;}
                }
                if(hit>=0)Impact(hit,Position(hit));
                else if(Shot.X<0||Shot.X>1040||Shot.Y<77||Shot.Y>651)Flight=-1;
            }
        }
        if(State==Mode.Play&&insert<0&&join<0&&Remaining<=0)State=Mode.Lost;
    }
}

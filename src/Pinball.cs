using System;
using System.Collections.Generic;

// Table coordinates are independent of perspective and display scaling.
sealed class Pinball {
    public const double Dt=1.0/360,Radius=10,Arm=91;
    public const int Pivot=139,BaseY=681,Width=498;
    public const double Rest=.386,Raised=-.55;
    public enum Phase {Ready,Playing,Lost,Over}
    public struct Rail {
        public double X,Y,U,V,R;
        public int Kind;
        public Rail(double x,double y,double u,double v,double r,int k){X=x;Y=y;U=u;V=v;R=r;Kind=k;}
    }
    public struct Bumper {
        public int X,Y,R;
        public Bumper(int x,int y,int r){X=x;Y=y;R=r;}
    }
    public readonly List<Rail> Rails=new List<Rail>();
    public readonly Bumper[] Bumps={new Bumper(181,224,31),new Bumper(317,224,31),new Bumper(249,311,31)};
    public readonly double[] Flash=new double[8];
    public struct Award {public double X,Y,Life; public int Points;}
    public readonly Award[] Awards=new Award[8];
    int awardSlot;
    public readonly double[] Angle={Rest,Rest};
    public readonly bool[] Held=new bool[2];
    public readonly double[] TrailX=new double[12],TrailY=new double[12];
    public Phase State;
    public bool Charging,Paused,Entered,SaveAvailable;
    public double X,Y,Vx,Vy,Power,Age,MsgTime,Shake;
    public int Score,Best,Ball,Round,Stage,Lights,Chain;
    public string Message;
    public Action<int> Sound,Record;
    double wait,combo,nudge,stuck;
    int steps;

    public Pinball(){
        // Rolled upper arch and the return lanes.
        double x=22,y=158;
        for(int i=1;i<=18;i++){
            double a=Math.PI+i*Math.PI/36,u=158+136*Math.Cos(a),v=158+136*Math.Sin(a);
            Add(x,y,u,v);x=u;y=v;
        }
        Add(158,22,386,22);
        x=386;y=22;
        for(int i=1;i<=18;i++){
            double a=-Math.PI/2+i*Math.PI/36,u=386+136*Math.Cos(a),v=158+136*Math.Sin(a);
            Add(x,y,u,v);x=u;y=v;
        }
        Add(522,158,522,763);Add(477,158,477,763);
        for(int i=0;i<4;i++)Add(126+82*i,92,126+82*i,146,5,1);
        for(int i=0;i<2;i++){
            int sign=i==0?1:-1,z=i==0?0:Width;
            if(i==0)Add(22,158,22,560);
            Add(z+sign*22,560,z+sign*54,617);
            Add(z+sign*54,617,z+sign*Pivot,BaseY);
            Add(z+sign*22,232,z+sign*76,293,6,1);
            Add(z+sign*76,293,z+sign*22,378,6,2+i);
            Add(z+sign*84,492,z+sign*85,572,6,1);
            Add(z+sign*85,572,z+sign*159,623,6,1);
            Add(z+sign*159,623,z+sign*84,492,6,4+i);
        }
        NewGame();
    }
    void Add(double x,double y,double u,double v,double r=5,int k=0){Rails.Add(new Rail(x,y,u,v,r,k));}
    public void NewGame(){
        Score=0;Round=1;Ball=1;Stage=Lights=0;Paused=false;
        Array.Clear(Flash,0,Flash.Length);Array.Clear(Awards,0,Awards.Length);Release();Ready(true);
    }
    void Ready(bool save){
        State=Phase.Ready;SaveAvailable=save;Charging=false;Power=0;Age=0;X=499;Y=680;
        Vx=Vy=0;stuck=nudge=Shake=combo=0;Chain=0;Entered=false;MsgTime=0;
        for(int i=0;i<TrailX.Length;i++){TrailX[i]=X;TrailY[i]=Y;}
    }
    public void Release(){Charging=false;Held[0]=Held[1]=false;Power=0;}
    public void Pause(){if(State!=Phase.Over){Paused=true;Release();}}
    public void Press(){
        if(Paused)return;
        if(State==Phase.Ready)Charging=true;
    }
    public void Launch(){
        if(Paused||!Charging||State!=Phase.Ready)return;
        Charging=false;State=Phase.Playing;
        Vy=-1300-Power*365;Vx=0;Sfx(0);
    }
    public void Nudge(){
        if(Paused||State!=Phase.Playing||!Entered||nudge>0)return;
        Vx+=X<249?195:-195;Vy-=135;nudge=1.4;Shake=.14;Sfx(1);
    }
    public int Goal {get{return Stage==2?3:7;}}
    public bool Save {get{return SaveAvailable&&Age<6;}}
    void Sfx(int index){if(Sound!=null)Sound(index);}
    void Say(string text,double seconds){Message=text;MsgTime=seconds;}
    void Points(int add){
        Score+=add;
        if(add<5000)Awards[awardSlot++%Awards.Length]=new Award{X=X,Y=Y,Life=.58,Points=add};
        if(Score>Best){Best=Score;if(Record!=null)Record(Best);}
    }
    void Hit(int group,int index,int lamp,int value){
        if(Flash[lamp]>.10)return;
        Flash[lamp]=.19;
        Chain=combo>0?Math.Min(5,Chain+1):1;combo=1.6;
        Points(value*Chain);Sfx(group==1?3:2);
        if(group!=Stage||(Lights&(1<<index))!=0)return;
        Lights|=1<<index;
        if(Lights!=Goal)return;
        Lights=0;Stage++;
        if(Stage==3){Stage=0;Round++;Points(20000);Say("星港抵达   +20,000",1.5);}
        else{Points(5000);Say("航段完成   +5,000",1.1);}
        Sfx(4);
    }
    void Drain(){
        bool save=Save;
        State=Phase.Lost;wait=1.1;Sfx(5);
        Say(save?"护盾救球":Ball<3?"下一颗球":"航行结束",wait);
    }
    public Rail Flipper(int i){
        int x=i==0?Pivot:Width-Pivot;
        return new Rail(x,BaseY,x+(i==0?1:-1)*Arm*Math.Cos(Angle[i]),BaseY+Arm*Math.Sin(Angle[i]),10,6);
    }
    // Resolve against a capsule, including instantaneous surface velocity at a rotating bat.
    bool Contact(Rail rail,double bounce,double omega,double kick){
        double dx=rail.U-rail.X,dy=rail.V-rail.Y;
        double t=Math.Max(0,Math.Min(1,((X-rail.X)*dx+(Y-rail.Y)*dy)/(dx*dx+dy*dy)));
        double nx=X-rail.X-t*dx,ny=Y-rail.Y-t*dy;
        double size=Radius+rail.R,dist=nx*nx+ny*ny;
        if(dist>=size*size)return false;
        dist=Math.Sqrt(dist);
        if(dist<1e-7){nx=0;ny=-1;}else{nx/=dist;ny/=dist;}
        X+=nx*(size-dist+.005);Y+=ny*(size-dist+.005);
        double vn=(Vx+omega*t*dy)*nx+(Vy-omega*t*dx)*ny;
        if(vn>=0)return false;
        double impulse=-(1+bounce)*vn+kick;
        Vx+=nx*impulse;Vy+=ny*impulse;
        return vn< -18;
    }
    public void Step(){
        if(Paused||State==Phase.Over)return;
        steps++;
        MsgTime-=Dt;Shake-=Dt;nudge-=Dt;combo-=Dt;
        if(combo<=0)Chain=0;
        for(int i=0;i<Flash.Length;i++)Flash[i]=Math.Max(0,Flash[i]-Dt);
        for(int i=0;i<Awards.Length;i++)Awards[i].Life-=Dt;
        for(int i=0;i<2;i++){
            double prev=Angle[i];
            Angle[i]=Held[i]?Math.Max(Raised,prev-13.8*Dt):Math.Min(Rest,prev+8.5*Dt);
            if(State==Phase.Playing&&Y>590&&Contact(Flipper(i),.53,(i==0?1:-1)*(Angle[i]-prev)/Dt,0)&&Angle[i]<prev)Sfx(1);
        }
        if(State==Phase.Ready){if(Charging)Power=Math.Min(1,Power+Dt*1.15);Y=680+Power*44;return;}
        if(State==Phase.Lost){
            wait-=Dt;
            if(wait<=0){
                if(Save)Ready(false);
                else if(Ball<3){Ball++;Ready(true);}
                else State=Phase.Over;
            }
            return;
        }
        if(steps%5==0){
            for(int i=TrailX.Length-1;i>0;i--){TrailX[i]=TrailX[i-1];TrailY[i]=TrailY[i-1];}
            TrailX[0]=X;TrailY[0]=Y;
        }
        if(Entered)Age+=Dt;
        double speed=Math.Sqrt(Vx*Vx+Vy*Vy);
        if(speed>1750){Vx*=1750/speed;Vy*=1750/speed;}
        double oldY=Y;
        Vy+=935*Dt;Vx*=.99983;Vy*=.99983;X+=Vx*Dt;Y+=Vy*Dt;
        if(!Entered&&Y<152&&X<462)Entered=true;
        if(!Entered&&Vy>0&&Y>670&&X>477){Ready(SaveAvailable);return;}
        if(Entered)Contact(new Rail(477,158,522,158,3,0),.7,0,0);
        foreach(var rail in Rails){
            bool sling=rail.Kind>=4;
            if(Contact(rail,rail.Kind==0?.87:.81,0,sling?300:rail.Kind>=2?235:0)){
                if(rail.Kind==2||rail.Kind==3)Hit(2,rail.Kind-2,rail.Kind+4,450);
                if(sling){Points(125);Sfx(1);}
            }
        }
        if(Y>575){
            for(int i=0;i<2;i++)Contact(Flipper(i),.46,0,0);
        }
        for(int i=0;i<3;i++){
            if((oldY-120)*(Y-120)<=0&&Math.Abs(X-(167+i*82))<38)Hit(1,i,i+3,600);
            var b=Bumps[i];
            double dx=X-b.X,dy=Y-b.Y,d=Math.Sqrt(dx*dx+dy*dy);
            if(d>=Radius+b.R||d==0)continue;
            dx/=d;dy/=d;X=b.X+dx*(Radius+b.R+.01);Y=b.Y+dy*(Radius+b.R+.01);
            double approach=Vx*dx+Vy*dy;
            if(approach<0){
                double impulse=Math.Max(735,-approach*.74+265)-approach;
                Vx+=impulse*dx;Vy+=impulse*dy;Hit(0,i,i,800);
            }
        }
        if(Y>786){Drain();return;}
        if(Entered&&speed<42&&!Held[0]&&!Held[1])stuck+=Dt;else stuck=0;
        if(stuck>1.3){Nudge();stuck=0;}
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using A=CardArt;

sealed partial class LandlordWindow {
    const int InteractionBase=30,FlightMs=520;
    enum Gesture {Taunt,Brick,Tomato}
    static readonly string[] gestureLabels={"嘲讽","砖头","番茄"};
    static readonly string[,] banter={
        {"你这牌是现印的？","刚出炉，还热乎呢！"},
        {"就这？我都没出汗。","先把你那把牌出完吧！"},
        {"你家炸弹受潮了？","专门留着招待你！"},
        {"快点呀，鱼都下班了！","别催，我在数你的牌。"},
        {"这手牌我闭眼都能赢。","那你倒是闭一个呀！"},
        {"牌技不错，跟谁学的？","跟你学的，反着打！"}
    };
    static readonly string[] brickReplies={"谁把墙拆了？","有本事拿牌砸我！","眼前怎么全是星星？"};
    static readonly string[] tomatoReplies={"再来个鸡蛋！","这颗还挺甜。","我的毛刚洗完！"};
    sealed class Effect {
        public Gesture Kind;
        public int Line,Age,Lane;
        public long Started;
    }
    // Each click starts immediately. Only the speech bubble is shared per seat.
    readonly List<Effect>[] effects={null,new List<Effect>(),new List<Effect>()};
    readonly Stopwatch effectClock=Stopwatch.StartNew();
    readonly Timer effectTimer=new Timer{Interval=16};
    int nextTaunt,nextBrick,nextTomato;
    static int SeatX(int seat){return seat==1?985:115;}
    static Rectangle InteractionBox(int id){
        int index=id-InteractionBase;
        return new Rectangle(SeatX(1+index/3)-93+64*(index%3),411,58,65);
    }
    void Interact(int id){
        int index=id-InteractionBase;
        var kind=(Gesture)(index%3);
        int line=kind==Gesture.Taunt?nextTaunt++%banter.GetLength(0):
            kind==Gesture.Brick?nextBrick++%brickReplies.Length:nextTomato++%tomatoReplies.Length;
        var shots=effects[1+index/3];
        shots.RemoveAll(f=>f.Kind==Gesture.Taunt);
        long now=effectClock.ElapsedMilliseconds;
        int lane=0;
        if(shots.Count>0){
            var previous=shots[shots.Count-1];
            if(now-previous.Started<FlightMs)lane=previous.Lane==1?-1:previous.Lane+1;
        }
        shots.Add(new Effect{Kind=kind,Line=line,Started=now,Lane=lane});
        effectTimer.Interval=16;effectTimer.Start();Invalidate();
    }
    void ClearEffects(){
        effectTimer.Stop();effects[1].Clear();effects[2].Clear();Invalidate();
    }
    void UpdateEffects(){
        AdvanceEffects(effectClock.ElapsedMilliseconds);
    }
    void AdvanceEffects(long now){
        bool any=false,moving=false;
        for(int seat=1;seat<=2;seat++){
            var shots=effects[seat];
            for(int i=shots.Count-1;i>=0;i--){
                var fx=shots[i];
                fx.Age=(int)(now-fx.Started);
                bool talk=fx.Kind==Gesture.Taunt;
                if(fx.Age>=(talk?3400:2350)){shots.RemoveAt(i);continue;}
                any=true;
                if(talk?fx.Age<170||fx.Age>=1550&&fx.Age<1830:fx.Age<1500)moving=true;
            }
        }
        if(!any)effectTimer.Stop();
        else effectTimer.Interval=moving?16:100;
        Invalidate();
    }
    int Shake(int seat){
        var shots=effects[seat];
        for(int i=shots.Count-1;i>=0;i--){
            var fx=shots[i];int ms=fx.Age-FlightMs;
            if(fx.Kind!=Gesture.Taunt&&ms>=0&&ms<330)return (int)(Math.Sin(ms*.082)*(330-ms)/30);
        }
        return 0;
    }
    static void Prop(Graphics g,Gesture kind,float x,float y,float scale,float angle){
        var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale);
        if(kind==Gesture.Taunt){
            A.Box(g,new Rectangle(-21,-16,42,28),10,Gold,None);
            Poly(g,Gold,-12,9,-14,20,-1,10);
            using(var pen=new Pen(Ink,3)){
                g.DrawLines(pen,new[]{new Point(-13,-10),new Point(-7,-6),new Point(-13,-4)});
                g.DrawLines(pen,new[]{new Point(13,-10),new Point(7,-6),new Point(13,-4)});
                g.DrawArc(pen,-6,-4,12,11,0,180);
            }
        }else if(kind==Gesture.Brick){
            Poly(g,A.C(0x9c3926),-24,-9,11,-9,24,-17,24,6,11,16,-24,16);
            Poly(g,A.C(0xe56642),-24,-7,11,-7,11,15,-24,15);
            Poly(g,A.C(0xffaa73),-24,-7,-11,-17,24,-17,11,-7);
            for(int i=0;i<3;i++)Oval(g,A.C(0x983626),-15+11*i,-14,8,4);
            Fill(g,A.C(0xff9770),-21,-4,25,2);
            Fill(g,A.C(0xc04c32),-7,10,14,2);
        }else{
            Oval(g,A.C(0xaf202c),-21,-15,42,36);
            Oval(g,A.C(0xff4938),-21,-16,41,33);
            Oval(g,A.C(0xffac84),-15,-8,8,6);
            Poly(g,A.C(0x75c64e),0,-13,-16,-15,-5,-18,-8,-23,1,-19,11,-23,7,-17,17,-13,5,-12,1,-6);
        }
        g.Restore(s);
    }
    void DrawInteractions(Graphics g,int seat){
        for(int k=0;k<3;k++){
            int id=InteractionBase+3*(seat-1)+k;
            var r=InteractionBox(id);
            bool hot=hover==id||pressed==id;
            if(pressed==id)r.Y+=2;
            A.Box(g,r,14,hot?A.C(0x286664):A.C(0x072c33,185),hot?Gold:A.C(0xa2dbca,110));
            Prop(g,(Gesture)k,r.X+29,r.Y+20,.63f,k==1?-16:0);
            A.Label(g,gestureLabels[k],r.X+29,r.Y+49,15,hot?Gold:Paper,true);
        }
    }
    static void Bubble(Graphics g,int seat,string words,int age,bool mine){
        int x=seat==1?938:162;
        var s=g.Save();g.TranslateTransform(x,104);
        float scale=.82f+.18f*Math.Min(1,age/125f);
        g.ScaleTransform(scale,scale);
        Color fill=mine?Gold:Paper;
        A.Box(g,new Rectangle(-134,-21,268,42),17,fill,None);
        if(!mine){
            int dx=SeatX(seat)-x;
            Poly(g,fill,dx-9,19,dx+8,19,dx,30);
        }
        A.Label(g,words,0,0,words.Length>15?15:17,Ink,true);g.Restore(s);
    }
    static void Star(Graphics g,int x,int y,float size,float angle){
        var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(size,size);
        Poly(g,Gold,0,-14,4,-5,14,-4,7,3,9,13,0,8,-9,13,-7,3,-14,-4,-4,-5);
        g.Restore(s);
    }
    static void Impact(Graphics g,Gesture kind,int x,int age){
        float t=age/950f;if(t>=1)return;
        float fade=Math.Min(1,4*(1-t));
        bool tomato=kind==Gesture.Tomato;
        if(tomato){
            var s=g.Save();g.TranslateTransform(x,195+8*t);
            float size=Math.Min(1,.38f+t*7)*fade;g.ScaleTransform(size,size);
            Color sauce=A.C(0xef3928,220);
            Oval(g,sauce,-31,-24,61,47);
            for(int i=0;i<8;i++){
                g.RotateTransform(45);Oval(g,sauce,-8,-33-i%3*4,16,23);
            }
            Oval(g,A.C(0xffab70),-16,-13,12,6);
            Poly(g,A.C(0x82ce40),-9,-26,1,-21,14,-29,9,-19,17,-12,4,-14,-4,-6,-3,-18);
            g.Restore(s);
        }
        for(int i=0;i<9;i++){
            double a=i*Math.PI*2/9;
            float r=18+Math.Min(1,t*4)*(32+(i%3)*5);
            int cx=x+(int)(Math.Cos(a)*r),cy=195+(int)(Math.Sin(a)*r+24*t*t);
            if(tomato){
                int d=(int)((12-i%3*2)*fade);
                if(d>0)Oval(g,A.C(0xff5235),cx-d/2,cy-d/2,d,d+2);
            }else Star(g,cx,cy,(.5f+.18f*(i%3))*fade,360*t+i*43);
        }
        if(!tomato&&t<.44f)Prop(g,kind,x,195-24*(float)Math.Sin(t*7),1.15f-t*2,-23+t*180);
    }
    static void DrawFlight(Graphics g,int seat,Effect fx){
        float t=fx.Age/(float)FlightMs,dx=SeatX(seat)-550;
        float arc=465+fx.Lane*142;
        for(int i=1;i<=4;i++){
            float u=t-i*.024f;if(u<0)break;
            Oval(g,A.C(0xffedb2,180-35*i),(int)(550+dx*u)-6,(int)(495-300*u-arc*u*(1-u))-6,13-i,13-i);
        }
        Prop(g,fx.Kind,550+dx*t,495-300*t-arc*t*(1-t),1.3f-.26f*t,(seat==1?1:-1)*t*540);
    }
    void DrawEffects(Graphics g){
        for(int seat=1;seat<=2;seat++){
            Effect reply=null;
            foreach(var fx in effects[seat]){
                if(fx.Kind==Gesture.Taunt)reply=fx;
                else if(fx.Age<FlightMs)DrawFlight(g,seat,fx);
                else{
                    Impact(g,fx.Kind,SeatX(seat)+fx.Lane*9,fx.Age-FlightMs);
                    reply=fx;
                }
            }
            if(reply==null)continue;
            int ms=reply.Age;
            if(reply.Kind==Gesture.Taunt){
                bool mine=ms<1650;
                Bubble(g,seat,mine?"我对"+names[seat]+"说  "+banter[reply.Line,0]:banter[reply.Line,1],
                    mine?ms:ms-1650,mine);
            }else{
                Bubble(g,seat,(reply.Kind==Gesture.Brick?brickReplies:tomatoReplies)[reply.Line],ms-FlightMs,false);
            }
        }
    }
}

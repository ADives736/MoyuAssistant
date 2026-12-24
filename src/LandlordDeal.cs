using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using A=CardArt;

sealed partial class LandlordWindow {
    const int Pitch=36,Travel=252,LastArrival=50*Pitch+Travel,DealDuration=LastArrival+185;
    readonly Timer dealTimer=new Timer{Interval=16};
    readonly Stopwatch dealClock=new Stopwatch();
    Bitmap dealBack;
    bool dealing=true,redealing;
    int dealMs;

    void StartDeal(bool again){
        ClearEffects();ReleaseMouse();
        dealing=true;redealing=again;dealMs=0;dealClock.Reset();
        Changed();
    }
    void AdvanceDeal(int ms){
        if(!dealing||popup!=Popup.None)return;
        dealMs=Math.Min(ms,DealDuration);
        if(dealMs>=DealDuration){
            dealing=false;ReleaseMouse();Schedule();
        }
        Invalidate();
    }
    int Received(int seat){
        if(!dealing)return game.Hands[seat].Count;
        int since=dealMs-Travel-seat*Pitch;
        return since<0?0:Math.Min(17,1+since/(3*Pitch));
    }
    // Insert each arriving card in sorted order. Neighbours slide half a slot
    // apart as it approaches, leaving the final layout identical to CardBox.
    int InsertionIndex(int card,int count){
        int index=0;
        for(int i=0;i<count;i++)if(game.DealOrder[i]>card)index++;
        return index;
    }
    static float Smooth(float t){
        t=Math.Min(1,Math.Max(0,t));
        return t*t*(3-2*t);
    }
    void DrawArrivals(Graphics g){
        int count=Received(0);
        int gap=count<17?InsertionIndex(game.DealOrder[count],count):0;
        float opening=count<17?Smooth(1-(Travel+count*3*Pitch-dealMs)/98f):0;
        int slot=0;
        foreach(int card in game.Hands[0]){
            if(Array.IndexOf(game.DealOrder,card,0,count)<0)continue;
            float x=550-47+Spacing*(slot-(count-1)*.5f+(slot<gap?-.5f:.5f)*opening);
            DrawFace(g,card,(int)Math.Round(x),521,94,132,overlapped:slot<count-1);
            slot++;
        }
    }
    void DealBack(Graphics g,float x,float y,float scale,float angle){
        // Every flying card and both fans share the same high-resolution back.
        if(dealBack==null){
            dealBack=new Bitmap(180,252,PixelFormat.Format32bppPArgb);
            using(var b=Graphics.FromImage(dealBack)){
                b.SmoothingMode=SmoothingMode.AntiAlias;
                b.ScaleTransform(3,3);DrawFace(b,-1,3,3,54,74);
            }
        }
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);
        g.ScaleTransform(scale,scale);g.DrawImage(dealBack,-30,-40,60,84);g.Restore(state);
    }
    void DrawDeal(Graphics g){
        DrawButton(g,SkipDeal,"跳过发牌   Enter");
        int landed=Received(0)+Received(1)+Received(2);
        A.Label(g,redealing?"无人叫分，重新发牌":"正在发牌",550,187,19,Gold,true);
        A.Box(g,new Rectangle(450,208,200,5),2,A.C(0x092d31,175),None);
        int bar=200*landed/51;
        if(bar>=4)A.Box(g,new Rectangle(450,208,bar,5),2,Gold,None);
        DrawArrivals(g);
        float tuck=Smooth((dealMs-LastArrival)/180f);
        for(int seat=1;seat<=2;seat++){
            int count=Received(seat),sign=seat==1?1:-1;
            for(int i=0;i<count;i++){
                float x=550+sign*(240+i*7+65*tuck);
                DealBack(g,x,256-8*(float)Math.Sin(i*Math.PI/16),.88f*(1-.93f*tuck),sign*(i-8)*1.6f);
            }
        }
        int launched=Math.Min(51,1+dealMs/Pitch);
        int layers=(51-launched+7)/8;
        for(int j=0;j<layers;j++)DealBack(g,550-j,308-j*2,1.32f,-4+j*.7f);
        for(int i=Math.Max(0,launched-8);i<launched;i++){
            float t=(dealMs-i*Pitch)/(float)Travel;
            if(t>=1)continue;
            int seat=i%3,k=i/3,sign=seat==1?1:-1;
            float u=1-(1-t)*(1-t),arc=4*t*(1-t);
            float x0=550-(50-i)/8,y0=308-2*((50-i)/8);
            if(seat!=0){
                float endX=550+sign*(240+k*7),endY=256-8*(float)Math.Sin(k*Math.PI/16);
                DealBack(g,x0+(endX-x0)*u,y0+(endY-y0)*u-38*arc,1.32f-.44f*t,sign*(24*arc+(k-8)*1.6f*t));
            }else{
                int card=game.DealOrder[k];
                float endX=550+Spacing*(InsertionIndex(card,k)-k*.5f);
                float x=x0+(endX-x0)*u,y=y0+(587-y0)*t-39*arc;
                var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform((endX-550)*.035f*arc);
                float flip=(float)Math.Cos(Math.PI*Smooth((t-.33f)/.55f));
                float scale=.76f+.24f*t;
                g.ScaleTransform(scale*Math.Max(.025f,Math.Abs(flip)),scale);
                if(flip>0)DealBack(g,0,0,1.74f,0);
                else DrawFace(g,card,-47,-66,94,132);
                g.Restore(s);
            }
        }
    }
}

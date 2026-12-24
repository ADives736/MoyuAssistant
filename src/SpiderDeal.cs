using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using A=SpiderArt;

sealed partial class SpiderWindow {
    readonly Timer dealTimer=new Timer{Interval=15};
    readonly Stopwatch dealWatch=new Stopwatch();
    Spider.Board dealLayout;
    Bitmap dealLayer;
    bool freshDeal,opening;
    int landed,dealMs;
    bool Dealing {get{return dealLayout!=null;}}
    int DealCount {get{return opening?54:10;}}
    int Departure(int i){
        // Deal the face-down rows briskly. Leave room for the last ten flips.
        return opening?Math.Min(i,44)*23+Math.Max(i-44,0)*44:i*55;
    }
    int Travel(int i){return opening&&i<44?288:396;}
    int Duration {get{return Departure(DealCount-1)+Travel(DealCount-1);}}

    void BeginDeal(Spider.Board previous){
        Stop();ResetSelection();hot=-1;Cursor=Cursors.Default;
        opening=previous==null;
        // Reconstruct the layout before automatic suit removal. Only the game
        // model owns the actual move, history and saved state.
        dealLayout=previous??game.State;
        if(!opening){
            for(int col=0;col<10;col++)
                previous.Piles[col].Add(previous.Stock[previous.Stock.Count-1-col]);
        }
        dealMs=0;dealWatch.Reset();ResetDealLayer();
        dealTimer.Tick-=DealTick;dealTimer.Tick+=DealTick;
        Invalidate();
    }
    void DealTick(object sender,EventArgs args){AdvanceDeal((int)dealWatch.ElapsedMilliseconds);}
    void AdvanceDeal(int ms){
        if(!Dealing)return;
        dealMs=ms;
        if(ms>=Duration)EndDeal(true);else Invalidate();
    }
    void EndDeal(bool resume){
        if(!Dealing)return;
        dealTimer.Stop();dealWatch.Reset();ResetDealLayer();dealLayout=null;
        if(game.Won)SetDialog(Dialog.Win);
        else if(resume)Resume();
        Invalidate();
    }
    void ResetDealLayer(){
        if(dealLayer!=null){dealLayer.Dispose();dealLayer=null;}
        landed=0;
    }
    int DealCard(int i,out int x,out int y){
        int col=i%10;
        int index=opening?i/10:dealLayout.Piles[col].Count-1;
        x=X(col);y=Y(col,index);
        return index<dealLayout.Down[col]?-1:dealLayout.Piles[col][index];
    }
    void DrawDeal(Graphics g){
#if TEST
        renderedFrames++;
#endif
        if(dealLayer==null){
            dealLayer=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
            using(var layer=Graphics.FromImage(dealLayer))PaintTable(layer);
            // Start time after the first paint, including after a cold launch.
            if(!dealWatch.IsRunning){dealWatch.Start();dealTimer.Start();}
        }
        // Stamp each landed card once, keeping only moving cards in the frame loop.
        if(landed<DealCount&&dealMs>=Departure(landed)+Travel(landed)){
            using(var layer=Graphics.FromImage(dealLayer)){
                ConfigureTable(layer);
                while(landed<DealCount&&dealMs>=Departure(landed)+Travel(landed)){
                    int x,y,c=DealCard(landed,out x,out y);
                    DrawCard(layer,c,x,y,false);landed++;
                }
            }
        }
        g.DrawImageUnscaled(dealLayer,0,0);ConfigureTable(g);
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.SmoothingMode=SmoothingMode.None;
        for(int i=landed;i<DealCount&&dealMs>=Departure(i);i++){
            int x,y,c=DealCard(i,out x,out y);
            double t=(dealMs-Departure(i))/(double)Travel(i);
            Fly(g,x,y,c,t);
        }
    }
    void Fly(Graphics g,int x,int y,int card,double t){
        // Match the visible top stock card, then ease into a full-size card.
        double fromX=888+15*(dealLayout.Stock.Count/10-1)+28.5,fromY=672;
        double u=1-Math.Pow(1-t,2.2);
        double rise=4*t*(1-t);
        float cx=(float)(fromX+(x+CW*.5-fromX)*u);
        float cy=(float)(fromY+(y+CH*.5-fromY)*u-65*rise);
        double turn=card<0?0:Math.Max(0,Math.Min(1,(t-.54)/.43));
        double side=Math.Cos(Math.PI*turn);
        float scale=(float)(.606+.394*u+.055*rise);
        float w=(float)Math.Max(2,CW*scale*Math.Abs(side)),h=CH*scale;
        var state=g.Save();
        g.TranslateTransform(cx,cy);
        g.RotateTransform((float)(-9*Math.Sin(Math.PI*t)));
        float lift=(float)(rise*13);
        using(var path=Ui.Round(new Rectangle(-(int)w/2,-(int)h/2+4+(int)lift,Math.Max(3,(int)w),(int)h),Math.Max(1,Math.Min(8,(int)w/3))))
        using(var shadow=new SolidBrush(A.C(0x001909,43)))g.FillPath(shadow,path);
        // A narrowing projected width and a tilted far edge simulate the flip.
        float skew=(float)(6*Math.Sin(Math.PI*turn));
        var corners=new[]{new PointF(-w/2,-h/2-skew),new PointF(w/2,-h/2+skew),new PointF(-w/2,h/2-skew)};
        g.DrawImage(Face(side<0?card:-1),corners);
        g.Restore(state);
    }
}

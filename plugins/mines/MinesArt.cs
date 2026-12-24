using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

sealed partial class MinesWindow {
    static Color C(int n){return Color.FromArgb((n>>16)&255,(n>>8)&255,n&255);}
    static readonly Color ink=C(0x163f43),sub=C(0x487176),green=C(0x096f63),white=C(0xf8fffa);
    static readonly int[] numbers={0,0x1e62be,0x108054,0xc43638,0x6142a3,0x943035,0x057988,0x242d3a,0x586669};
    static readonly string[] levels={"初级","中级","高级"};
    static void Label(Graphics g,string s,float x,float y,float size,Color c,bool bold=false,string face="Microsoft YaHei UI"){
        using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(c))
        using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(s,font,brush,x,y,f);
    }
    static void Block(Graphics g,Rectangle r,int radius,Color color){
        using(var b=new SolidBrush(color))using(var p=Ui.Round(r,radius))g.FillPath(b,p);
    }
    static void Mine(Graphics g,float x,float y,float scale){
        var snap=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        using(var pen=new Pen(C(0x122734),3.5f)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            for(int i=0;i<4;i++){g.DrawLine(pen,-16,0,16,0);g.RotateTransform(45);}
        }
        using(var b=new LinearGradientBrush(new Point(-8,-12),new Point(9,13),C(0x4c6375),C(0x0c1524)))g.FillEllipse(b,-12,-12,24,24);
        g.FillEllipse(Brushes.White,-7,-7,5,5);
        g.Restore(snap);
    }
    public static void GameIcon(Graphics g){
        using(var shape=Ui.Round(new Rectangle(0,0,60,60),15))
        using(var fill=new LinearGradientBrush(new Point(0,0),new Point(0,61),C(0xffb66c),C(0xf3614c)))g.FillPath(fill,shape);
        Mine(g,28,32,1.25f);
        using(var p=new Pen(Color.White,2.3f)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawLine(p,44,16,49,11);g.DrawLine(p,47,21,53,21);g.DrawLine(p,39,12,39,7);
        }
    }
    static void Flag(Graphics g,float x,float y,float scale){
        var snap=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        using(var p=new Pen(ink,3)){g.DrawLine(p,-5,-13,-5,12);g.DrawLine(p,-12,12,4,12);}
        using(var b=new SolidBrush(C(0xff5347)))g.FillPolygon(b,new[]{new Point(-6,-14),new Point(13,-8),new Point(-6,0)});
        g.Restore(snap);
    }
    static void TimerIcon(Graphics g,int x,int y){
        using(var p=new Pen(green,2.2f)){
            p.LineJoin=LineJoin.Round;g.DrawEllipse(p,x-10,y-10,20,20);
            g.DrawLine(p,x,y,x,y-7);g.DrawLine(p,x,y,x+5,y+2);
        }
    }
    static void Medal(Graphics g,int x,int y){
        var state=g.Save();g.TranslateTransform(x,y);
        using(var b=new SolidBrush(C(0xf17350)))g.FillPolygon(b,new[]{new Point(-6,3),new Point(-9,12),new Point(0,9),new Point(9,12),new Point(6,3)});
        using(var b=new SolidBrush(C(0xf4aa27)))g.FillEllipse(b,-10,-12,20,20);
        using(var p=new Pen(C(0xffec9c),2))g.DrawEllipse(p,-6,-8,12,12);
        g.Restore(state);
    }
    void Button(Graphics g,int id,string title,bool primary=false){
        Rectangle r=Rect(id);
        bool inactive=id==Pause&&!Playing;
        var fill=primary?green:C(0xe1eeea);
        if(id==hot&&!inactive)fill=primary?C(0x085449):C(0xc6e5da);
        if(id==down&&id==hot)r.Y+=2;
        Block(g,r,10,fill);
        Label(g,title,r.X+r.Width/2f,r.Y+r.Height/2f,14,primary?white:inactive?C(0x869e9d):ink,true);
    }
    static string Stamp(long ms){return String.Format("{0:00}:{1:00}",ms/60000,ms/1000%60);}
    void Head(Graphics g){
        Button(g,Back,"‹  迷你游戏");Button(g,Pause,paused?"继续":"暂停");Button(g,Restart,"新一局",true);
        int mid=(w-56)/2;
        Mine(g,mid-34,32,.78f);Label(g,"扫雷",mid+11,31,22,ink,true);
        Block(g,new Rectangle(Inset,70,w-2*Inset,43),13,C(0xdcebe6));
        for(int i=0;i<3;i++){
            var r=Rect(PickLevel+i);
            if(i==board.Level)Block(g,r,10,Color.White);
            else if(hot==PickLevel+i)Block(g,r,10,C(0xecf5f1));
            string s=levels[i]+"  "+MineField.Widths[i]+" × "+MineField.Heights[i];
            Label(g,s,r.X+r.Width/2,r.Y+18,14,i==board.Level?green:sub,i==board.Level);
        }
        int space=(w-2*Inset)/3;
        for(int i=0;i<3;i++){
            int center=Inset+space*i+space/2;
            if(i==0)Flag(g,center-39,150,.82f);
            if(i==1)TimerIcon(g,center-43,150);
            if(i==2)Medal(g,center-43,150);
            Label(g,i==0?"剩余雷数":i==1?"本局用时":"最佳用时",center+10,137,12,sub);
            string value=i==0?(board.Total-board.Flags).ToString("00"):i==1?Stamp(Millis):best[board.Level]==0?"--:--":Stamp(best[board.Level]);
            Label(g,value,center+10,159,22,ink,true,"Consolas");
        }
    }
    void Board(Graphics g){
        var area=new Rectangle(Inset-5,BoardY-5,w-2*Inset+10,board.Rows*cell+10);
        Block(g,area,12,C(0xb9d2c9));
        if(paused){
            Label(g,"已暂停",w/2,area.Y+area.Height/2-18,26,ink,true);
            Label(g,"点击棋盘或按 P 继续",w/2,area.Y+area.Height/2+24,15,sub);
            return;
        }
        using(var font=new Font("Segoe UI",cell*.56f,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            for(int i=0;i<board.Open.Length;i++){
                var r=Rect(i);int x=r.X+cell/2,y=r.Y+cell/2;
                bool hit=board.Hit==i,exposed=board.Hit>=0&&board.Mine[i]&&!board.Flag[i];
                bool over=i==hot&&!board.Finished,pressed=over&&down==i;
                r.Inflate(-1,-1);
                if(exposed||board.Open[i]){
                    Block(g,r,4,hit?C(0xff6c56):exposed?C(0xffc5ac):over?Color.White:C(0xf9f7e9));
                    if(exposed)Mine(g,x,y,cell*.021f);
                    else if(board.Number[i]>0){
                        using(var b=new SolidBrush(C(numbers[board.Number[i]])))
                            g.DrawString(board.Number[i].ToString(),font,b,x,y-1,fmt);
                    }
                }else{
                    int shade=(i%board.Cols+i/board.Cols)%2;
                    int depth=pressed?0:Math.Max(2,cell/12);
                    Block(g,r,6,C(0x176d61));r.Height-=depth;
                    Block(g,r,6,pressed?C(0x148876):over?C(0x60ceaa):shade==0?C(0x2da892):C(0x37b39a));
                    using(var p=new Pen(Color.FromArgb(70,255,255,255),1.4f))
                        g.DrawLine(p,r.X+5,r.Y+2,r.Right-6,r.Y+2);
                    if(board.Flag[i]){
                        Flag(g,x,y-depth/2,cell*.023f);
                        if(board.Hit>=0&&!board.Mine[i]){
                            using(var p=new Pen(Color.White,3.5f))g.DrawLine(p,r.Left+3,r.Top+3,r.Right-3,r.Bottom-3);
                        }
                    }
                }
            }
        }
    }
    void Footer(Graphics g){
        string msg=board.Won?(record?"全部扫清，刷新最佳用时！":"全部扫清，恭喜过关！"):
            board.Hit>=0?"踩到地雷了，按 F2 再来一局":
            paused?"计时已暂停":notice??(!board.Started?"首击安全，点击任意格子开始":"旗数匹配时，点数字可展开周围格子");
        Label(g,msg,w/2,h-55,16,board.Hit>=0?C(0xb13f30):green,true);
        Label(g,failed?"进度未能写入本机，本次仍可继续。":"左键翻格     ·     右键插旗     ·     P 暂停     ·     Esc 返回",w/2,h-25,13,sub);
    }
    protected override void Render(Graphics g){
        g.Clear(C(0xf0f7f3));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(ScaleFactor,ScaleFactor);
        Head(g);Board(g);Footer(g);
        if(pending>=0){
            using(var b=new SolidBrush(Color.FromArgb(130,4,39,42)))g.FillRectangle(b,0,0,w,h);
            Block(g,new Rectangle(w/2-190,h/2-105,380,214),18,white);
            Label(g,"重新开始？",w/2,h/2-61,21,ink,true);
            Label(g,"将结束当前进度，开始"+levels[pending]+"局（"+MineField.Totals[pending]+" 雷）。",w/2,h/2-12,14,sub);
            Button(g,Cancel,"继续本局");Button(g,Confirm,"开始新局",true);
        }
    }
}


using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static partial class PinArt {
    static readonly Color Slate=C(0x101b30),Edge=C(0x364767),Dim=C(0x9db2cd);
    public static readonly Rectangle[] Buttons={
        new Rectangle(565,700,122,42),new Rectangle(695,700,122,42),
        new Rectangle(565,753,122,45),new Rectangle(695,753,122,45)
    };
    static void Dashboard(Graphics g){
        Txt(g,"S T A R P O R T    /    0 9",Sky,14,691,40,true,"Consolas");
        Txt(g,"星 港 弹 球",C(0x364c81),34,693,82,true);
        Txt(g,"星 港 弹 球",Ice,34,691,79,true);
        Box(g,Slate,565,117,252,165,13,Edge);
        Box(g,C(0x070d16),577,153,228,58,7,C(0x263549));
        Txt(g,"当前得分",Dim,14,612,136);
        Txt(g,"最高分",Dim,14,609,240);
        Box(g,Slate,565,298,252,215,13,Edge);
        Txt(g,"飞行任务",Dim,14,612,322);
        Line(g,Edge,1,new PointF(582,344),new PointF(800,344));
        Box(g,Slate,565,528,252,156,13,Edge);
        string[] actions={"蓄力发射","左右挡板","晃动球台","暂停 / 继续"};
        string[] inputs={"空格","←  →","X","P"};
        for(int i=0;i<4;i++){
            int y=555+34*i;
            Txt(g,actions[i],Dim,14,636,y);
            Box(g,C(0x23314a),709,y-13,84,26,6,C(0x3e5270));Txt(g,inputs[i],Ice,14,751,y,true);
        }
    }
    static void Readouts(Graphics g,Pinball m,bool sound,int highlight){
        Txt(g,"球  "+m.Ball+" / 3",Gold,14,768,136,true);
        Txt(g,m.Score.ToString("00000000"),Gold,40,691,182,true,"Consolas");
        for(int i=156;i<209;i+=3)Line(g,C(0x0b0e12,66),.8f,new PointF(581,i),new PointF(800,i));
        Txt(g,m.Best.ToString("N0"),Ice,19,741,240,true,"Consolas");
        Txt(g,"第 "+m.Round+" 轮",Ice,14,766,322);
        string[] objective={"点亮三座反应堆","穿越三道星门","击中两侧紫色靶"};
        string[] tip={"撞击金色圆盘","经过顶部蓝色通道","瞄准球台两侧的斜轨"};
        Txt(g,objective[m.Stage],Lamp[m.Stage],20,691,371,true);
        Txt(g,tip[m.Stage],Dim,14,691,403);
        int n=m.Goal==3?2:3;
        for(int i=0;i<n;i++){
            var a=new PointF(691+(i-(n-1)*.5f)*49,441);
            bool lit=(m.Lights&(1<<i))!=0;
            Ring(g,Lamp[m.Stage],a,11,1.6f);
            if(lit){Fade(g,Lamp[m.Stage],a,22);Disc(g,Ice,a,6);}
            else Txt(g,(i+1).ToString(),Dim,12,a.X,a.Y,true);
        }
        Txt(g,m.Chain>1?"连续命中  × "+m.Chain:m.Stage<2?"奖励   +5,000":"奖励   +20,000",m.Chain>1?Gold:Dim,15,691,481,true);
        string[] labels={m.Paused?"继续":"暂停",sound?"音效  开":"音效  关","重新开局","返回文件夹"};
        for(int i=0;i<4;i++){
            var r=Buttons[i];bool hot=highlight==i;
            Box(g,hot?C(0x255374):i==3?C(0x174557):Slate,r.X,r.Y,r.Width,r.Height,9,hot?Sky:Edge);
            Txt(g,labels[i],i==3?Sky:Ice,15,r.X+r.Width/2,r.Y+r.Height/2);
        }
    }
    static void Active(Graphics g,Pinball m,double clock){
        float pulse=(float)(.5+.5*Math.Sin(clock*4.8));
        for(int k=0;k<3;k++)for(int i=0;i<(k==2?2:3);i++){
            int id=k*3+i;var b=m.Bumps[i];
            PointF a=k==0?P(b.X,b.Y,10):k==1?P(167+i*82,120):P(i==0?48:450,335,9);
            bool active=m.Stage==k,lit=active&&(m.Lights&(1<<i))!=0;
            bool hit=m.Flash[id]>.01;
            float r=k==0?19:k==1?13:11;
            Color c=Lamp[k];
            if(active||hit)Fade(g,Color.FromArgb(hit?255:lit?194:74+(int)(80*pulse),c),a,r*2.2f);
            Disc(g,hit?Color.White:lit?c:Ink,a,r);Ring(g,c,a,r,active?2.4f:1.4f);
            if(k==0)Ring(g,lit||hit?Ink:Gold,a,r-4,1);
            Txt(g,(i+1).ToString(),lit||hit?Ink:c,k==0?20:14,a.X,a.Y,true,"Consolas");
        }
        for(int i=0;i<2;i++){
            var arm=m.Flipper(i);
            Band(g,C(0x040817,200),24,arm.X,arm.Y,arm.U,arm.V,-4);
            Band(g,C(0x851e35),21,arm.X,arm.Y,arm.U,arm.V,1);
            Band(g,C(0xff5145),20,arm.X,arm.Y,arm.U,arm.V,6);
            Band(g,C(0xffdfac),13,arm.X,arm.Y,arm.U,arm.V,7);
            Band(g,C(0xff7151),5,arm.X,arm.Y,arm.U,arm.V,8);
            var p=P(arm.X,arm.Y,9);Disc(g,C(0x531633),p,8);Sphere(g,p.X,p.Y,6);
        }
        double pos=m.State==Pinball.Phase.Ready?m.Y+12:692;
        Band(g,C(0x6f809e),10,499,pos,499,764);
        for(int j=0;j<15;j++)Band(g,Ice,2,490,pos+(760-pos)*j/15,508,pos+(760-pos)*(j+.65)/15);
        Band(g,Gold,8,487,pos,511,pos);
        if(m.State==Pinball.Phase.Ready){
            for(int i=0;i<10;i++)Band(g,m.Power*10>i?Gold:C(0x325370),5,490,638-12*i,508,638-12*i);
        }
        if(m.State==Pinball.Phase.Playing||m.State==Pinball.Phase.Ready){
            if(m.State==Pinball.Phase.Playing)for(int i=11;i>=0;i--){
                Disc(g,Color.FromArgb(95-7*i,Sky),P(m.TrailX[i],m.TrailY[i],9),8.5f-i*.56f);
            }
            var a=P(m.X,m.Y,10);float r=(float)(9.4+m.Y*.002);
            Disc(g,C(0x010417,174),P(m.X+3,m.Y+3),r);
            Fade(g,C(0x77e7ff,155),a,21);
            Sphere(g,a.X,a.Y,r);
        }
        foreach(var hit in m.Awards){
            if(hit.Life<=0)continue;
            var at=P(hit.X,hit.Y,34+(.58-hit.Life)*58);
            float y=Math.Max(25,at.Y);
            int alpha=(int)Math.Min(255,hit.Life*890);
            Txt(g,"+"+hit.Points,Color.FromArgb(alpha,Ink),16,at.X+1,y+1,true,"Consolas");
            Txt(g,"+"+hit.Points,Color.FromArgb(alpha,Gold),16,at.X,y,true,"Consolas");
        }
        if(m.State==Pinball.Phase.Ready||m.MsgTime>0||m.Save&&m.State==Pinball.Phase.Playing){
            string msg=m.State==Pinball.Phase.Ready?(m.Charging?"松开发射   "+(int)(100*m.Power)+"%":"按住空格蓄力，松开发射"):
                m.MsgTime>0?m.Message:"护盾保护   "+(int)Math.Ceiling(6-m.Age)+" s";
            Box(g,C(0x061222,237),137,759,235,37,10,C(0x5689aa));
            Txt(g,msg,m.Charging?Gold:Ice,15,254,777,true);
        }
        if(m.Paused||m.State==Pinball.Phase.Over){
            bool over=m.State==Pinball.Phase.Over;
            Box(g,C(0x050c20,247),100,352,320,126,18,Sky);
            Txt(g,over?"本局得分  "+m.Score.ToString("N0"):"已暂停",Gold,24,260,394,true);
            Txt(g,over?"按 Enter 再来一局":"按 P 继续游戏",Ice,16,260,440);
        }
    }
    public static void Draw(Graphics g,Bitmap backdrop,Pinball m,double time,bool sound,int highlight){
        g.DrawImageUnscaled(backdrop,0,0);Setup(g);
        g.ScaleTransform(backdrop.Width/(float)W,backdrop.Height/(float)H);
        Readouts(g,m,sound,highlight);Active(g,m,time);
    }
}

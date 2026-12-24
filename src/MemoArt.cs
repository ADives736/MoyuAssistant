using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class MemoPanel {
    static void Fill(Graphics g,Rectangle r,int radius,Color color){
        using(var shape=Ui.Round(r,radius))
        using(var brush=new SolidBrush(color))g.FillPath(brush,shape);
    }
    public static void DrawIcon(Graphics g){
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var outline=Ui.Round(new Rectangle(0,0,60,60),15)){
            g.SetClip(outline,CombineMode.Intersect);
            g.FillRectangle(Brushes.White,0,0,60,60);
            using(var band=new LinearGradientBrush(new Point(0,0),new Point(0,20),
                    Color.FromArgb(255,216,91),Color.FromArgb(255,180,38)))
                g.FillRectangle(band,0,0,60,19);
            using(var rule=new Pen(Color.FromArgb(213,223,223),1.6f))
                for(int y=29;y<=49;y+=10)g.DrawLine(rule,0,y,60,y);
            using(var margin=new Pen(Color.FromArgb(249,155,119),1.5f))g.DrawLine(margin,15,19,15,60);
            for(int i=0;i<4;i++){
                int x=12+12*i;
                Fill(g,new Rectangle(x-2,8,5,9),2,Color.FromArgb(199,130,23));
                Fill(g,new Rectangle(x-2,6,5,9),2,Color.White);
            }
        }
        g.Restore(state);
    }
    void Caption(Graphics g,string text,Rectangle r,int size,Color color,bool bold=false,
            TextFormatFlags align=TextFormatFlags.HorizontalCenter){
        using(var f=Face(size,bold))
            TextRenderer.DrawText(g,text,f,r,color,align|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|
                TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
    void DrawRow(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=list.Items.Count)return;
        using(var b=new SolidBrush(Paper))e.Graphics.FillRectangle(b,e.Bounds);
        Row(e.Graphics,(MemoNote)list.Items[e.Index],e.Bounds,list.Focused&&list.SelectedIndex==e.Index);
    }
    void Row(Graphics g,MemoNote note,Rectangle bounds,bool active){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int x=bounds.X,y=bounds.Y,w=bounds.Width;
        var card=new Rectangle(x+1,y+1,w-3,Math.Min(Px(81),bounds.Height-Px(5)));
        Fill(g,card,Px(15),Color.White);
        if(active)using(var shape=Ui.Round(card,Px(15)))
            using(var pen=new Pen(Ui.Green,1.4f*scale))g.DrawPath(pen,shape);
        Fill(g,new Rectangle(x+Px(15),y+Px(20),Px(4),Px(42)),Px(2),Amber);
        string text=note.Text.Trim();
        int split=text.IndexOfAny(new[]{'\r','\n'});
        string title=split<0?text:text.Substring(0,split);
        string detail=split<0?"":text.Substring(split).TrimStart().Replace("\r","").Replace('\n',' ');
        string date=note.Updated.Date==DateTime.Today?note.Updated.ToString("HH:mm"):note.Updated.ToString("yyyy/M/d");
        Caption(g,title.Length==0?"空白备忘录":title,new Rectangle(x+Px(32),y+Px(11),w-Px(139),Px(31)),
            16,Ink,true,TextFormatFlags.Left);
        Caption(g,date,new Rectangle(x+w-Px(103),y+Px(12),Px(86),Px(30)),12,Muted,false,TextFormatFlags.Right);
        Caption(g,detail.Length==0?"无正文":detail,new Rectangle(x+Px(32),y+Px(42),w-Px(49),Px(27)),
            13,Muted,false,TextFormatFlags.Left);
    }
    void EmptyArt(Graphics g){
        var s=g.Save();
        g.TranslateTransform(Px(195),Px(270));g.ScaleTransform(scale,scale);
        using(var b=new SolidBrush(Color.FromArgb(255,240,203)))g.FillEllipse(b,-69,-69,138,138);
        g.RotateTransform(-9);g.ScaleTransform(1.45f,1.45f);g.TranslateTransform(-30,-30);
        Fill(g,new Rectangle(-1,3,62,61),15,Color.FromArgb(38,149,102,26));
        DrawIcon(g);
        g.Restore(s);
        Caption(g,"还没有备忘录",Box(20,363,350,34),20,Ink,true);
        Caption(g,"记下待办、灵感，或一句提醒",Box(20,405,350,26),14,Muted);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);PaintPage(e.Graphics,false);
    }
    public void PaintPreview(Graphics g){g.Clear(Paper);PaintPage(g,true);}
    void PaintPage(Graphics g,bool preview){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Caption(g,"备忘录",Box(92,11,206,42),18,Ink,true);
        if(preview)Caption(g,back.Text,back.Bounds,15,Ink);
        if(current!=null){
            Fill(g,Box(20,69,350,559),Px(18),Color.White);
            string date=notes.Contains(current)?current.Updated.ToString("yyyy年M月d日  HH:mm"):"首行将作为标题";
            Caption(g,date,Box(36,78,318,33),13,Muted);
            using(var p=new Pen(Paper,2*scale))g.DrawLine(p,Px(36),Px(113),Px(354),Px(113));
            string status=saveError??(delay.Enabled?"等待保存…":notes.Contains(current)?"已保存到本机":"输入后自动保存");
            Caption(g,status,Box(29,637,258,35),13,saveError==null?Muted:Color.Firebrick,false,TextFormatFlags.Left);
            if(preview){
                Fill(g,done.Bounds,Px(8),Ui.Green);Caption(g,"完成",done.Bounds,15,Color.White);
                using(var f=Face(16))TextRenderer.DrawText(g,editor.Text,f,editor.Bounds,Ink,TextFormatFlags.WordBreak|
                    TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl);
            }
            return;
        }
        if(notes.Count==0)EmptyArt(g);
        else{
            Fill(g,Box(20,69,350,46),Px(15),Color.White);
            using(var p=new Pen(Muted,1.8f*scale)){
                g.DrawEllipse(p,Box(37,84,13,13));g.DrawLine(p,Px(48),Px(95),Px(54),Px(101));
            }
            if(list.Items.Count==0)Caption(g,"没有找到匹配的备忘录",Box(20,305,350,40),15,Muted);
            if(preview){
                Caption(g,search.TextLength==0?"搜索备忘录":search.Text,search.Bounds,15,Muted,false,TextFormatFlags.Left);
                for(int i=0;i<Math.Min(list.Items.Count,5);i++)Row(g,(MemoNote)list.Items[i],
                    new Rectangle(list.Left,list.Top+i*list.ItemHeight,list.Width,list.ItemHeight),false);
            }
        }
        string summary=notes.Count==0?"仅保存在本机":list.Items.Count+" 条备忘录";
        Caption(g,warning??summary,Box(16,587,358,28),12,warning==null?Muted:Color.Firebrick);
        if(preview){
            Fill(g,create.Bounds,Px(8),Ui.Green);Caption(g,create.Text,create.Bounds,16,Color.White);
        }
    }
}

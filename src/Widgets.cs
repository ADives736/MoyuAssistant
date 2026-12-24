using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class Chip : Button {
    bool hover;
    public bool Primary;
    public Color Swatch;
    public Chip(string label,Action action){
        Text=label;Font=HostFonts.Face(9.5f);Cursor=Cursors.Hand;
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        Click+=delegate{action();};
        MouseEnter+=delegate{hover=true;Invalidate();};MouseLeave+=delegate{hover=false;Invalidate();};
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Ui.Round(new Rectangle(0,0,Width-1,Height-1),Ui.Px(8)))
        using(var b=new SolidBrush(Primary?(hover?Color.FromArgb(9,92,78):Ui.Green):hover||Focused?Ui.Pale:Parent.BackColor))
            g.FillPath(b,path);
        if(!Swatch.IsEmpty){
            var dot=new Rectangle((Width-Ui.Px(18))/2,(Height-Ui.Px(18))/2,Ui.Px(18),Ui.Px(18));
            using(var brush=new SolidBrush(Swatch))g.FillEllipse(brush,dot);
            g.DrawEllipse(Pens.Silver,dot);
        }else TextRenderer.DrawText(g,Text,Font,ClientRectangle,!Enabled?Color.Gray:Primary?Color.White:Ui.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }
}

class CropView : Control {
    public Bitmap Page;
    public Rectangle Box;
    Point origin;
    public Action<bool> Finish;
    public CropView(){
        DoubleBuffered=true;Cursor=Cursors.Cross;TabStop=true;
        MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right){Finish(false);return;} origin=e.Location;Capture=true;};
        MouseMove+=(s,e)=>{if(Capture&&e.Button==MouseButtons.Left){
            Box=Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(e.X,origin.X),Math.Min(e.Y,origin.Y),Math.Max(e.X,origin.X),Math.Max(e.Y,origin.Y)));Invalidate();
        }};
        MouseUp+=delegate{Capture=false;};
        DoubleClick+=delegate{if(Valid)Finish(true);};
    }
    public bool Valid {get{return Box.Width>=60&&Box.Height>=30;}}
    protected override void OnPaint(PaintEventArgs e){
        if(Page==null)return;
        var g=e.Graphics;
        g.DrawImage(Page,ClientRectangle);
        using(var mask=new Region(ClientRectangle))
        using(var b=new SolidBrush(Color.FromArgb(135,10,28,30)))
        using(var pen=new Pen(Color.FromArgb(34,206,164),Ui.Px(2))){
            mask.Exclude(Box);g.FillRegion(b,mask);g.DrawRectangle(pen,Box);
        }
    }
}

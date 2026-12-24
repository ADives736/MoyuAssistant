using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Only pixels from the WebView's visible viewport are passed to this class.
static class Ink {
    static int Gray(byte b,byte g,byte r){return (29*b+150*g+77*r)>>8;}
    public static unsafe Bitmap Extract(Bitmap source, Rectangle crop, Color color, int strength, bool pass) {
        var output=new Bitmap(crop.Width,crop.Height,PixelFormat.Format32bppPArgb);
        var input=source.LockBits(crop, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var dest=output.LockBits(new Rectangle(Point.Empty,crop.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try {
            // Each tile estimates its own paper tone so the gutter doesn't set the page color.
            int[] histogram=new int[256];
            for(int top=0;top<crop.Height;top+=64) for(int left=0;left<crop.Width;left+=96){
                Array.Clear(histogram,0,256);
                int bottom=Math.Min(crop.Height,top+64),right=Math.Min(crop.Width,left+96),paper=0;
                for(int y=top;y<bottom;y+=2) {
                    byte* p=(byte*)input.Scan0+y*input.Stride+4*left;
                    for(int x=left;x<right;x+=2,p+=8){
                        int v=Gray(p[0],p[1],p[2]);
                        if(++histogram[v]>histogram[paper])paper=v;
                    }
                }
                bool light=paper>=128;
                int range=Math.Max(55,(light?paper:255-paper)*70/100);
                for(int y=top;y<bottom;y++){
                    byte* p=(byte*)input.Scan0+y*input.Stride+4*left;
                    byte* d=(byte*)dest.Scan0+y*dest.Stride+4*left;
                    for(int x=left;x<right;x++,p+=4,d+=4){
                        int v=Gray(p[0],p[1],p[2]);
                        int delta=(light?paper-v:v-paper)-9;
                        int a=Math.Min(255,Math.Max(0,delta)*255/range)*strength/100;
                        // One unit keeps the empty space draggable on a layered window.
                        if(a==0&&!pass)a=1;
                        d[0]=(byte)(color.B*a/255);d[1]=(byte)(color.G*a/255);
                        d[2]=(byte)(color.R*a/255);d[3]=(byte)a;
                    }
                }
            }
        } finally {source.UnlockBits(input); output.UnlockBits(dest);}
        return output;
    }
}

sealed class FloatingPage : Form {
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend {public byte op,flags,opacity,alpha;}
    [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,ref Point pos,ref Size size,IntPtr src,ref Point start,int key,ref Blend blend,int flags);
    [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
    public bool Pass;
    public Action<int> Turn;
    public Action Restore;
    public Action Toggle;
    public Action<int> Adjust;
    public Action<int> Zoom;
    public Action ChangeColor;
    Point offset;
    public FloatingPage(){
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false;TopMost=true;Cursor=Cursors.SizeAll;
        var menu=new ContextMenuStrip();
        menu.Items.Add("返回微信读书    Alt + W",null,delegate{Restore();});
        menu.Items.Add("开启鼠标穿透    Alt + X",null,delegate{Toggle();});
        menu.Items.Add("文字颜色…",null,delegate{ChangeColor();});
        menu.Items.Add("放大文字",null,delegate{Zoom(1);});
        menu.Items.Add("缩小文字",null,delegate{Zoom(-1);});
        menu.Items.Add("文字深一点",null,delegate{Adjust(10);});
        menu.Items.Add("文字淡一点",null,delegate{Adjust(-10);});
        ContextMenuStrip=menu;
        MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)offset=e.Location;};
        MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left&&Capture)Location=new Point(MousePosition.X-offset.X,MousePosition.Y-offset.Y);};
        MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Restore();};
        MouseWheel+=(s,e)=>{if(ModifierKeys==Keys.Control)Zoom(Math.Sign(e.Delta));else Turn(-Math.Sign(e.Delta));};
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Restore();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Restore();}};
    }
    protected override void Dispose(bool disposing){
        if(disposing&&ContextMenuStrip!=null)ContextMenuStrip.Dispose();
        base.Dispose(disposing);
    }
    protected override CreateParams CreateParams {
        get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80|(Pass?0x20:0);return cp;}
    }
    public void PaintPage(Bitmap ink,double scale,bool pass){
        if(Pass!=pass){Pass=pass;UpdateStyles();}
        var size=new Size((int)Math.Round(ink.Width*scale),(int)Math.Round(ink.Height*scale));
        var pos=Location;
        var area=Screen.FromPoint(new Point(pos.X+20,pos.Y+20)).WorkingArea;
        pos.X=Math.Max(area.Left,Math.Min(area.Right-size.Width,pos.X));
        pos.Y=Math.Max(area.Top,Math.Min(area.Bottom-size.Height,pos.Y));
        Bounds=new Rectangle(pos,size);
        using(var scaled=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(scaled)){
                g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(ink,new Rectangle(Point.Empty,size));
            }
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bits=scaled.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bits);
            try{
                var blend=new Blend{opacity=255,alpha=1};var start=Point.Empty;
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref start,0,ref blend,2))
                    throw new Win32Exception();
            } finally{SelectObject(dc,old);DeleteObject(bits);DeleteDC(dc);}
        }
    }
}

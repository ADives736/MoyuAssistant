using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// Native game windows keep their board and viewport size while the visible
// portion zooms. Only a transient rendering of the game's own canvas is used.
public abstract class GameWindow : Form {
    Bitmap preview;
    Rectangle viewport;
    Point clientOrigin;
    protected abstract void Render(Graphics graphics);

    public void PreparePreview(){
        ReleasePreview();
        var p=PointToScreen(Point.Empty);
        clientOrigin=new Point(p.X-Left,p.Y-Top);
        preview=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
        using(var graphics=Graphics.FromImage(preview))Render(graphics);
        viewport=ClientRectangle;
    }
    public void ZoomPreview(Rectangle rect){
        rect.Offset(-clientOrigin.X,-clientOrigin.Y);
        viewport=Rectangle.Intersect(rect,ClientRectangle);
        Invalidate();
    }
    public void ReleasePreview(){
        if(preview==null)return;
        preview.Dispose();preview=null;
        if(!IsDisposed)Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        if(preview==null){Render(e.Graphics);return;}
        if(viewport.Width<=0||viewport.Height<=0)return;
        e.Graphics.InterpolationMode=InterpolationMode.Bilinear;
        e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
        e.Graphics.DrawImage(preview,viewport);
    }
    protected override void WndProc(ref Message m){
        // The scaled preview is not yet aligned with the live board's hit boxes.
        // Let system commands and hotkeys through, but discard extra clicks.
        if(preview!=null&&m.Msg>=0x201&&m.Msg<=0x209)return;
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){
        if(disposing&&preview!=null){preview.Dispose();preview=null;}
        base.Dispose(disposing);
    }
}

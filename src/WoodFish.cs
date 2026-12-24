using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    WoodFish wood;
    bool inWood;
    void OpenWood(){
        if(wood==null){
            var root=testing?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data"):
                Path.GetDirectoryName(wallpaperFile);
            wood=new WoodFish(ClientSize,Path.Combine(root,"woodfish.txt"),testing,GoDesktop,()=>CanAnimate);
            wood.Hide();Controls.Add(wood);
        }
        PresentPanel(PanelKind.Wood,true);
    }
    void LeaveWood(){
        if(!inWood)return;
        inWood=false;wood.Hide();Text="摸鱼助手";
    }
}

sealed partial class WoodFish : UserControl {
    const int None=-1,Back=0,Sound=1,Fish=2;
    static readonly Rectangle BackBox=new Rectangle(12,13,82,44),SoundBox=new Rectangle(318,12,60,46);
    readonly Action home;
    readonly Func<bool> canAnimate;
    readonly bool testing;
    int hover=None,pressed=None;
    Point anchor;
    bool dragging;
    readonly Timer woodFrames=new Timer{Interval=16};
    readonly Stopwatch woodClock=Stopwatch.StartNew();
    readonly List<long> knocks=new List<long>();
    const int KnockLife=780;
    long merit,woodLastSave;
    readonly string woodFile;
    bool woodSound=true,woodDirty,woodSaveFailed,woodMotion;
    WoodKnock woodTone;

    public WoodFish(Size size,string file,bool test,Action back,Func<bool> animations){
        home=back;woodFile=file;testing=test;canAnimate=animations;
        Size=size;DoubleBuffered=true;TabStop=true;AutoScaleMode=AutoScaleMode.None;
        AccessibleName="电子木鱼";
        if(!testing)LoadWood();
        woodFrames.Tick+=delegate{
            long t=woodClock.ElapsedMilliseconds;
            while(knocks.Count>0&&t-knocks[0]>=KnockLife)knocks.RemoveAt(0);
            if(woodDirty&&(knocks.Count==0||t-woodLastSave>=1000))SaveWood();
            if(knocks.Count==0)woodFrames.Stop();
            Invalidate();
        };
        VisibleChanged+=delegate{if(!Visible)RestWood();};
    }
    public void Command(Keys key){
        if(!Visible)return;
        if(key==Keys.M)ToggleWoodSound();
        else if(key==Keys.Enter||key==Keys.Space)StrikeWood();
        Invalidate();
    }
    int Hit(Point p){
        int x=p.X*390/Width,y=p.Y*700/Height;
        if(BackBox.Contains(x,y))return Back;
        if(SoundBox.Contains(x,y))return Sound;
        if(x>=68&&x<=304&&y>=350&&y<=533)return Fish;
        if(x>=204&&x<=351&&Math.Abs(y-310-(x-230)*.64)<29)return Fish;
        return None;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        pressed=Hit(e.Location);dragging=pressed==None;anchor=e.Location;Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(dragging&&e.Button==MouseButtons.Left){
            var parent=FindForm();
            if(parent!=null)parent.Location=new Point(MousePosition.X-anchor.X,MousePosition.Y-anchor.Y);
            return;
        }
        int id=Hit(e.Location);if(id==hover)return;
        hover=id;Cursor=hover==None?Cursors.Default:Cursors.Hand;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=None;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button!=MouseButtons.Left)return;
        dragging=false;int id=pressed;pressed=None;Invalidate();
        if(id!=Hit(e.Location))return;
        if(id==Fish)StrikeWood();
        if(id==Sound)ToggleWoodSound();
        if(id==Back)home();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture){pressed=None;dragging=false;Invalidate();}
    }
    void LoadWood(){
        try{
            if(!File.Exists(woodFile))return;
            var lines=File.ReadAllLines(woodFile);
            long count;bool sound;
            if(lines.Length!=2||!long.TryParse(lines[0],out count)||count<0||!bool.TryParse(lines[1],out sound)){
                woodSaveFailed=true;return;
            }
            merit=count;woodSound=sound;
        }catch(IOException){woodSaveFailed=true;}catch(UnauthorizedAccessException){woodSaveFailed=true;}
    }
    void SaveWood(){
        woodLastSave=woodClock.ElapsedMilliseconds;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(woodFile));
            string tmp=woodFile+".new";
            File.WriteAllLines(tmp,new[]{merit.ToString(),woodSound.ToString()});
            if(File.Exists(woodFile))File.Replace(tmp,woodFile,null);else File.Move(tmp,woodFile);
            woodDirty=woodSaveFailed=false;
        }catch(IOException){woodSaveFailed=true;}catch(UnauthorizedAccessException){woodSaveFailed=true;}
    }
    void StrikeWood(){
        if(merit==long.MaxValue)return;
        merit++;woodDirty=true;
        if(woodSound&&!testing){
            if(woodTone==null)woodTone=new WoodKnock();
            woodTone.Play();
        }
        woodMotion=canAnimate();
        if(!woodMotion){knocks.Clear();woodFrames.Stop();}
        woodFrames.Interval=woodMotion?16:KnockLife;
        if(knocks.Count==4)knocks.RemoveAt(0);
        knocks.Add(woodClock.ElapsedMilliseconds);
        woodFrames.Start();
    }
    void ToggleWoodSound(){
        woodSound=!woodSound;woodDirty=true;SaveWood();
    }
    void RestWood(){
        woodFrames.Stop();knocks.Clear();hover=pressed=None;dragging=false;
        if(woodDirty)SaveWood();
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){
            RestWood();woodFrames.Dispose();
            if(woodTone!=null)woodTone.Dispose();
        }
        base.Dispose(disposing);
    }
}

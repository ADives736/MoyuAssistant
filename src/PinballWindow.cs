using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

sealed class PinballWindow : GameWindow, IMiniGame {
    readonly Action leave;
    readonly bool testing;
    readonly string recordPath;
    readonly Pinball game=new Pinball();
    readonly Timer timer=new Timer{Interval=15};
    readonly Stopwatch clock=new Stopwatch();
    readonly SoundPlayer[] tones=new SoundPlayer[6];
    readonly Bitmap backdrop;
    bool sound,dirty;
    double last,buffer,lastFx;
    int hover=-1;
    public PinballWindow(Action back,bool test){
        leave=back;testing=test;
        Text="星港弹球    ·    迷你游戏";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;KeyPreview=true;ImeMode=ImeMode.Disable;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        var area=Screen.PrimaryScreen.WorkingArea;
        float scale=Math.Min(Ui.Dpi,Math.Min((area.Height-Ui.Px(56))/(float)PinArt.H,(area.Width-Ui.Px(40))/(float)PinArt.W));
        ClientSize=new Size((int)(PinArt.W*scale),(int)(PinArt.H*scale));
        if(test){Opacity=0;ShowInTaskbar=false;}
        recordPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoyuReader","starport.txt");
        if(!test){
            try{int best;if(int.TryParse(File.ReadAllText(recordPath),out best))game.Best=Math.Max(0,best);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        game.Record=delegate{dirty=true;};
        game.Sound=Effect;
        backdrop=PinArt.Backdrop(game,ClientSize);
        timer.Tick+=delegate{Frame();};
        Deactivate+=delegate{Pause();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)Pause();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;leave();}};
    }
    void SaveRecord(){
        if(!dirty||testing)return;
        try{Directory.CreateDirectory(Path.GetDirectoryName(recordPath));File.WriteAllText(recordPath,game.Best.ToString());dirty=false;}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Effect(int i){
        if(!sound||testing)return;
        double sec=clock.Elapsed.TotalSeconds;
        if(i==1&&sec-lastFx<.08)return;
        try{
            if(tones[i]==null)tones[i]=MakeTone(i);
            tones[i].Stream.Position=0;tones[i].Play();lastFx=sec;
        }catch(Exception){sound=false;}
    }
    static SoundPlayer MakeTone(int id){
        // Short synthesized cabinet sounds. No external audio or system volume changes.
        int[] freq={170,175,525,776,660,315};
        int hz=22050,n=new[]{4300,1250,3200,2300,8700,6100}[id];
        var data=new MemoryStream();var w=new BinaryWriter(data);
        w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
        w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
        w.Write(0x61746164);w.Write(n*2);
        double phase=0;
        for(int j=0;j<n;j++){
            double t=(double)j/n;
            double f=freq[id]*(id==0?1+4*t:id==4?t<.33?1:t<.66?1.25:1.5:id==5?1-.72*t:1-.16*t);
            phase+=Math.PI*2*f/hz;
            w.Write((short)(6200*(Math.Sin(phase)+.24*Math.Sin(2.02*phase))*Math.Pow(1-t,1.7)*Math.Min(1,j/40.0)));
        }
        w.Flush();data.Position=0;return new SoundPlayer(data);
    }
    public void Reveal(){
        Show();WindowState=FormWindowState.Normal;
        if(!testing)Activate();
        clock.Start();last=clock.Elapsed.TotalSeconds;
        if(!testing&&!game.Paused&&game.State!=Pinball.Phase.Over)timer.Start();
        Invalidate();
    }
    public void Conceal(){Pause();Hide();}
    void Pause(){
        if(game.State!=Pinball.Phase.Ready)game.Pause();else game.Release();
        timer.Stop();clock.Stop();SaveRecord();Invalidate();
    }
    void Continue(){
        game.Paused=false;clock.Start();last=clock.Elapsed.TotalSeconds;buffer=0;
        if(!testing)timer.Start();Invalidate();
    }
    protected override void OnActivated(EventArgs e){
        base.OnActivated(e);
        if(!testing&&game.State==Pinball.Phase.Ready&&!game.Paused)Continue();
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            SaveRecord();timer.Dispose();backdrop.Dispose();
            foreach(var t in tones)if(t!=null){t.Stream.Dispose();t.Dispose();}
        }
        base.Dispose(disposing);
    }
    void Frame(){
        double t=clock.Elapsed.TotalSeconds;
        buffer+=Math.Min(.08,t-last);last=t;
        while(buffer>=Pinball.Dt){game.Step();buffer-=Pinball.Dt;}
        if(game.State==Pinball.Phase.Over){SaveRecord();timer.Stop();}
        timer.Interval=game.State==Pinball.Phase.Ready&&!game.Charging&&!game.Held[0]&&!game.Held[1]?48:15;
        Invalidate();
    }
    protected override void Render(Graphics g){
        if(game.Shake>0)g.TranslateTransform((float)(game.Shake*21*Math.Sin(clock.Elapsed.TotalSeconds*128)),0);
        PinArt.Draw(g,backdrop,game,clock.Elapsed.TotalSeconds,sound,hover);
    }
    void Command(int button){
        switch(button){
            case 0:if(game.State==Pinball.Phase.Over)return;
                if(game.Paused)Continue();else{game.Pause();Pause();}break;
            case 1:sound=!sound;if(sound)Effect(3);break;
            case 2:SaveRecord();game.NewGame();Continue();break;
            case 3:leave();return;
        }
        Invalidate();
    }
    int HitButton(Point p){
        for(int i=0;i<PinArt.Buttons.Length;i++)if(PinArt.Buttons[i].Contains(p.X*PinArt.W/ClientSize.Width,p.Y*PinArt.H/ClientSize.Height))return i;
        return -1;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        int id=HitButton(e.Location);
        if(id!=hover){hover=id;Cursor=id<0?Cursors.Default:Cursors.Hand;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        int id=HitButton(e.Location);
        if(id>=0){if(e.Button==MouseButtons.Left)Command(id);return;}
        if(game.Paused||e.X>ClientSize.Width* .65)return;
        if(game.State==Pinball.Phase.Ready)game.Press();
        else game.Held[e.Button==MouseButtons.Right||e.X>ClientSize.Width*.31?1:0]=true;
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);game.Launch();game.Held[0]=game.Held[1]=false;
    }
    protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||base.IsInputKey(key);}
    protected override void OnKeyDown(KeyEventArgs e){
        base.OnKeyDown(e);var key=e.KeyCode;
        if(e.Alt||e.Control)return;
        if(key==Keys.Left||key==Keys.Z||key==Keys.A)game.Held[0]=!game.Paused;
        if(key==Keys.Right||key==Keys.OemQuestion||key==Keys.D)game.Held[1]=!game.Paused;
        if(key==Keys.Space)game.Press();
        if(key==Keys.X)game.Nudge();
        e.Handled=true;
    }
    protected override void OnKeyUp(KeyEventArgs e){
        base.OnKeyUp(e);var key=e.KeyCode;
        if(key==Keys.Left||key==Keys.Z||key==Keys.A)game.Held[0]=false;
        if(key==Keys.Right||key==Keys.OemQuestion||key==Keys.D)game.Held[1]=false;
        if(key==Keys.Space)game.Launch();
        if(key==Keys.Escape)Command(3);
        if(key==Keys.P)Command(0);
        if(key==Keys.M)Command(1);
        if(key==Keys.F2||key==Keys.Enter&&game.State==Pinball.Phase.Over)Command(2);
        e.Handled=true;
    }
#if TEST
    public void TestRender(Graphics g){PinArt.Draw(g,backdrop,game,0,sound,-1);}
    public Pinball TestGame {get{return game;}}
    public void KeyCheck(Keys k,bool down){if(down)OnKeyDown(new KeyEventArgs(k));else OnKeyUp(new KeyEventArgs(k));}
#endif
}

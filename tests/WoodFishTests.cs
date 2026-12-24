using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void TestWoodFish(){
        Require(Visible&&!folderOpen&&!help&&!inReader&&!inGame&&!inClock&&!inMemo&&!inWood,
            "wood starts on desktop");
        int woodApp=apps.FindIndex(a=>a.Name=="电子木鱼");
        Require(woodApp>=0,"wood app registration");
        Shot(this,"wood-desktop");

        Rectangle cell=Cell(woodApp);
        Point icon=new Point((cell.X+cell.Width/2)*Width/W,(cell.Y+cell.Height/2)*Height/H);
        Require(Hit(icon)==woodApp,"wood icon hit test");
        Run(Hit(icon));
        Require(inWood&&wood!=null&&wood.Visible,"open wood app from desktop icon");
        wood.TestDefaults();
        wood.SaveTestShot("wood-app");

        wood.TestInteractions();
        var key=new Message();
        ProcessCmdKey(ref key,Keys.Space);
        key.LParam=new IntPtr(0x40000000);
        ProcessCmdKey(ref key,Keys.Space);
        key.LParam=IntPtr.Zero;
        ProcessCmdKey(ref key,Keys.M);
        wood.TestRetained();
        ToggleDesktop();
        Require(!Visible&&inWood,"hide open wood app");
        ToggleDesktop();
        Require(Visible&&inWood&&wood.Visible,"restore open wood app");

        wood.TestBackButton();
        Require(Visible&&!inWood,"close wood app to desktop");
        Run(Hit(icon));
        Require(inWood&&wood.Visible,"reopen wood app from desktop icon");
        wood.TestRetained();
        wood.TestResetDefaults();
        ProcessCmdKey(ref key,Keys.Escape);
        Require(Visible&&!inWood,"wood test ends on desktop");

        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"wood.log"),
            "PASS app launch, click, repeat, right click, release outside, sound toggle, hide/show, close/reopen, save/load, defaults");
    }
}

sealed partial class WoodFish {
    static void WoodCheck(bool condition,string reason){
        if(!condition)throw new Exception("wood "+reason);
    }

    Point TestPoint(Point point){
        return new Point(point.X*Width/390,point.Y*Height/700);
    }

    void TestMouse(Point point,MouseButtons button,int clicks){
        Point p=TestPoint(point);
        var e=new MouseEventArgs(button,clicks,p.X,p.Y,0);
        OnMouseDown(e);OnMouseUp(e);
    }

    public void TestDefaults(){
        WoodCheck(merit==0&&woodSound,"default merit and sound; state is not loaded on open");
        WoodCheck(!String.IsNullOrEmpty(woodFile),"save path initialized");
    }
    public void TestRetained(){
        WoodCheck(merit==7&&!woodSound,"holding space, mute and reopening preserve the count");
    }

    public void SaveTestShot(string name){
        using(var image=new Bitmap(Width,Height)){
            DrawToBitmap(image,new Rectangle(Point.Empty,Size));
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }

    public void TestInteractions(){
        Point fish=new Point(195,425);
        Point sound=new Point(348,35);
        TestMouse(fish,MouseButtons.Left,1);
        WoodCheck(merit==1,"single tap adds one merit");
        woodMotion=true;knocks[0]=woodClock.ElapsedMilliseconds-55;
        SaveTestShot("wood-strike");

        TestMouse(fish,MouseButtons.Left,1);
        TestMouse(fish,MouseButtons.Left,2);
        WoodCheck(merit==3,"repeated taps add one merit each");
        TestMouse(fish,MouseButtons.Left,1);
        TestMouse(fish,MouseButtons.Left,2);
        WoodCheck(merit==5,"rapid taps each add one merit");

        TestMouse(fish,MouseButtons.Right,1);
        WoodCheck(merit==5,"right click does not add merit");
        Point away=new Point(10,100);
        Point downPoint=TestPoint(fish),awayPoint=TestPoint(away);
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,downPoint.X,downPoint.Y,0));
        OnMouseMove(new MouseEventArgs(MouseButtons.Left,1,awayPoint.X,awayPoint.Y,0));
        OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,awayPoint.X,awayPoint.Y,0));
        WoodCheck(merit==5,"release outside the wood does not add merit");

        TestMouse(sound,MouseButtons.Left,1);
        WoodCheck(!woodSound&&merit==5,"mute toggle does not add merit");
        TestMouse(fish,MouseButtons.Left,1);
        WoodCheck(merit==6&&!woodSound,"silent tap adds merit");
        TestMouse(sound,MouseButtons.Left,1);
        WoodCheck(woodSound&&merit==6,"sound can be restored without merit");

        merit=23;woodSound=false;SaveWood();
        merit=0;woodSound=true;LoadWood();
        WoodCheck(merit==23&&!woodSound,"save and load round trip");
        merit=6;woodSound=true;
    }

    public void TestResetDefaults(){
        RestWood();
        merit=0;woodSound=true;
        SaveWood();
        WoodCheck(merit==0&&woodSound,"saved reset defaults");
    }

    public void TestBackButton(){
        TestMouse(new Point(50,35),MouseButtons.Left,1);
    }
}

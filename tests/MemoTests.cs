using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;

static class MemoTests {
    static void Check(bool ok,string name){if(!ok)throw new Exception("memo "+name);}

    public static void Run(string root){
        if(String.IsNullOrEmpty(root))throw new ArgumentException("root");
        string testRoot=Path.Combine(root,"memo-tests-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);
        try{
            TestRoundTripAndOrder(Path.Combine(testRoot,"roundtrip"));
            TestCorruptIsolation(Path.Combine(testRoot,"corrupt"));
            TestDelete(Path.Combine(testRoot,"delete"));
            TestAtomicSave(Path.Combine(testRoot,"atomic"));
        }finally{
            if(Directory.Exists(testRoot))Directory.Delete(testRoot,true);
        }
    }

    static MemoStore EmptyStore(string directory){
        Directory.CreateDirectory(directory);
        var store=new MemoStore(directory);
        int unreadable;
        var notes=store.Load(out unreadable);
        Check(notes!=null&&notes.Count==0&&unreadable==0,"first read");
        return store;
    }

    static void TestRoundTripAndOrder(string directory){
        var store=EmptyStore(directory);
        var first=new MemoNote();
        first.Id=Guid.NewGuid();
        first.Text="第一行\r\n第二行：中文备忘录";
        store.Save(first);
        int unreadable;
        var notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==1,"initial save");
        Check(notes[0].Id==first.Id&&notes[0].Text==first.Text,"multiline round trip");
        Check(notes[0].Updated!=default(DateTime),"initial updated time");

        Thread.Sleep(30);
        var second=new MemoNote();
        second.Id=Guid.NewGuid();
        second.Text="较新的备忘录";
        store.Save(second);
        notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==2,"two saved notes");
        Check(notes[0].Id==second.Id&&notes[1].Id==first.Id,"newest first");

        DateTime previous=notes[1].Updated;
        Thread.Sleep(30);
        notes[1].Text="更新后的第一行\n更新后的第二行";
        store.Save(notes[1]);
        notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==2,"updated note count");
        Check(notes[0].Id==first.Id&&notes[0].Text=="更新后的第一行\n更新后的第二行","update round trip");
        Check(notes[0].Updated>previous,"updated timestamp");
        Check(notes[1].Id==second.Id,"updated ordering");
    }

    static void TestCorruptIsolation(string directory){
        var store=EmptyStore(directory);
        var first=new MemoNote();
        first.Id=Guid.NewGuid();first.Text="保留的备忘录";
        var second=new MemoNote();
        second.Id=Guid.NewGuid();second.Text="损坏测试备忘录";
        store.Save(first);store.Save(second);

        string[] files=Directory.GetFiles(directory);
        Check(files.Length==2,"one file per note");
        File.WriteAllBytes(files[0],new byte[]{0,255,17,93,0,128,255,1});
        int unreadable;
        var notes=store.Load(out unreadable);
        Check(unreadable==1&&notes.Count==1,"corrupt note isolated");
        Check((notes[0].Id==first.Id&&notes[0].Text==first.Text)||
              (notes[0].Id==second.Id&&notes[0].Text==second.Text),"valid note retained");
    }

    static void TestDelete(string directory){
        var store=EmptyStore(directory);
        var note=new MemoNote();
        note.Id=Guid.NewGuid();note.Text="待删除";
        store.Save(note);
        int unreadable;
        var notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==1,"before delete");
        store.Delete(notes[0]);
        notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==0,"delete");
    }

    static void TestAtomicSave(string directory){
        var store=EmptyStore(directory);
        var note=new MemoNote { Id=Guid.NewGuid(), Text="原始内容" };
        store.Save(note);
        string path=Path.Combine(directory,note.Id.ToString("N")+".memo");
        string unrelated=Path.Combine(directory,"unrelated.tmp");
        File.WriteAllText(unrelated,"other writer");
        DateTime updated=note.Updated;
        note.Text="覆盖后的内容";

        bool failed=false;
        using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            try{store.Save(note);}
            catch(IOException){failed=true;}
            catch(UnauthorizedAccessException){failed=true;}
        }
        Check(failed&&note.Updated==updated,"locked note rejected overwrite");
        int unreadable;
        var notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==1&&notes[0].Text=="原始内容","failed overwrite kept original");
        Check(Directory.GetFiles(directory,"*.tmp").Length==1&&File.ReadAllText(unrelated)=="other writer",
            "failed overwrite cleaned its temporary file");

        store.Save(note);
        notes=store.Load(out unreadable);
        Check(unreadable==0&&notes.Count==1&&notes[0].Text==note.Text,"overwrite succeeded after retry");
        Check(Directory.GetFiles(directory,"*.tmp").Length==1&&File.ReadAllText(unrelated)=="other writer",
            "successful overwrite kept unrelated temporary file");
    }
}

partial class Launcher {
    static string CreateMemoTestDirectory(){
        string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        // TestMemoExit reads the note after Close(), so wait for the message loop to exit.
        Application.ApplicationExit+=delegate{
            if(Directory.Exists(root))Directory.Delete(root,true);
        };
        return root;
    }
    void TestMemoExit(){
        OpenMemo();
        MemoStore store=memo.PrepareExit();
        Close();
        int skipped;
        var notes=store.Load(out skipped);
        Require(notes.Count==1&&notes[0].Text=="退出时保留这段文字","flush on close");
        store.Delete(notes[0]);
        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"memo.log"),", shutdown");
    }
    void TestMemo(){
        string root=AppDomain.CurrentDomain.BaseDirectory;
        string log=Path.Combine(root,"memo.log");
        File.WriteAllText(log,"Testing memos");
        MemoTests.Run(root);
        Shot(this,"memo-home");
        testMotion=true;
        Run(Hit(new Point(330*Width/W,220*Height/H)));
        TestDuration("memo open");
        Require(inMemo&&memo.Visible&&reader==null,"memo desktop icon");
        Shot(this,"memo-empty");
        memo.TestEdit();
        Shot(this,"memo-editor");
        ToggleDesktop();Require(!Visible,"hide memo");
        ToggleDesktop();Require(inMemo&&Visible&&memo.Visible,"resume memo");
        memo.TestList();
        Shot(this,"memo-list");
        memo.Back();TestDuration("memo close");
        Require(!inMemo&&!memo.Visible&&Visible,"memo home");
        testMotion=false;OpenMemo();
        memo.TestReload();GoDesktop();
        OpenMemo();memo.TestRemoval();GoDesktop();
        File.WriteAllText(log,"PASS storage, encryption round trip, corruption isolation, open, edit, autosave, hide, search, reload, delete, transitions");
    }
}

partial class MemoPanel {
    static void Verify(bool ok,string name){if(!ok)throw new Exception("memo "+name);}
    public MemoStore PrepareExit(){
        var message=new Message();
        ProcessCmdKey(ref message,Keys.Control|Keys.N);
        editor.Text="退出时保留这段文字";
        return store;
    }
    public void TestEdit(){
        Verify(notes.Count==0&&create.Visible,"empty");
        create.PerformClick();Back();
        Verify(notes.Count==0,"skip empty draft");
        create.PerformClick();
        editor.Text="周五采购清单\r\n咖啡豆、柠檬和一袋冰块";
        var wait=System.Diagnostics.Stopwatch.StartNew();
        while(delay.Enabled&&wait.ElapsedMilliseconds<2200){Application.DoEvents();Thread.Sleep(5);}
        int bad;
        Verify(store.Load(out bad).Count==1&&!delay.Enabled,"timer save");
        editor.AppendText("\r\n下班路上取快递");
    }
    public void TestList(){
        int bad;
        Verify(store.Load(out bad)[0].Text==editor.Text&&editor.Text.EndsWith("取快递"),"flush when hidden");
        Back();create.PerformClick();editor.Text="会议记录\r\n下周三上午十点，二楼会议室";Back();
        Verify(list.Items.Count==2,"two notes");
        search.Text="咖啡";
        Verify(list.Items.Count==1,"body search");
        var message=new Message();
        search.Focus();
        ProcessCmdKey(ref message,Keys.Enter);
        Verify(current!=null,"open search result");
        editor.AppendText("。");
        ProcessCmdKey(ref message,Keys.Control|Keys.S);
        Verify(!delay.Enabled&&current.Text.EndsWith("。"),"manual save");
        ProcessCmdKey(ref message,Keys.Escape);
        Verify(list.Items.Count==2&&notes[0].Text.EndsWith("。"),"edited first");
    }
    public void TestReload(){
        Verify(notes.Count==2&&notes.Exists(n=>n.Text.EndsWith("取快递。")),"reopen");
        Edit(notes[0]);DeleteCurrent();
        Edit(notes[0]);DeleteCurrent();
        create.PerformClick();editor.Text="从托盘返回桌面";
    }
    public void TestRemoval(){
        Verify(notes.Count==1&&notes[0].Text=="从托盘返回桌面","delete and save on exit to home");
        Edit(notes[0]);DeleteCurrent();
    }
}

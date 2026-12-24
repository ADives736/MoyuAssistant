using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Launcher {
    MemoPanel memo;
    bool inMemo;
    void OpenMemo(){
        if(memo==null){
            string root=testing?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh-data",Guid.NewGuid().ToString("N")):
                Path.GetDirectoryName(wallpaperFile);
            memo=new MemoPanel(ClientSize,Path.Combine(root,"Memos"),GoDesktop);
            memo.Hide();Controls.Add(memo);
        }
        memo.Reload();
        PresentPanel(PanelKind.Memo,true);
    }
    void LeaveMemo(){
        if(!inMemo)return;
        inMemo=false;memo.Hide();Text="摸鱼助手";
    }
}

sealed partial class MemoPanel : UserControl {
    static readonly Color Paper=Color.FromArgb(245,248,246),Ink=Color.FromArgb(24,55,58),
        Muted=Color.FromArgb(86,111,112),Amber=Color.FromArgb(245,170,43);
    readonly MemoStore store;
    readonly Action home;
    readonly TextBox search=new TextBox(),editor=new TextBox();
    readonly ListBox list=new ListBox();
    readonly Chip back,create,done,remove;
    readonly Timer delay=new Timer{Interval=500};
    readonly float scale;
    List<MemoNote> notes;
    MemoNote current;
    string warning,saveError;
    bool loading,drag;
    Point anchor;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr window,int message,IntPtr value,string text);

    int Px(int n){return (int)Math.Round(n*scale);}
    Rectangle Box(int x,int y,int w,int h){return new Rectangle(Px(x),Px(y),Px(w),Px(h));}
    Font Face(int size,bool bold=false){
        return new Font("Microsoft YaHei UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    void Place(Control control,Rectangle bounds,int fontSize){
        control.Font=Face(fontSize);control.ForeColor=Ink;control.Bounds=bounds;
        control.TabIndex=Controls.Count;Controls.Add(control);
    }
    public MemoPanel(Size size,string directory,Action goHome){
        store=new MemoStore(directory);home=goHome;
        AutoScaleMode=AutoScaleMode.None;Size=size;scale=Width/390f;
        DoubleBuffered=true;BackColor=Paper;
        back=new Chip("‹  桌面",Back);
        create=new Chip("＋  新建备忘录",delegate{Edit(new MemoNote{Id=Guid.NewGuid(),Text=""});}){Primary=true};
        done=new Chip("完成",Back){Primary=true};
        remove=new Chip("删除",ConfirmDelete);
        search.BorderStyle=editor.BorderStyle=BorderStyle.None;
        search.AccessibleName="搜索备忘录";
        search.HandleCreated+=delegate{SendMessage(search.Handle,0x1501,new IntPtr(1),"搜索备忘录");};
        search.TextChanged+=delegate{if(!loading)Filter();};
        list.AccessibleName="备忘录列表";list.BorderStyle=BorderStyle.None;list.IntegralHeight=false;
        list.BackColor=Paper;list.DrawMode=DrawMode.OwnerDrawFixed;
        list.DrawItem+=DrawRow;
        list.MouseClick+=delegate(object sender,MouseEventArgs e){
            int index=list.IndexFromPoint(e.Location);
            if(e.Button==MouseButtons.Left&&index>=0)Edit((MemoNote)list.Items[index]);
        };
        editor.AccessibleName="备忘录内容，首行作为标题";
        editor.Multiline=true;editor.AcceptsReturn=true;editor.WordWrap=true;editor.MaxLength=0;
        editor.ScrollBars=ScrollBars.Vertical;
        editor.TextChanged+=delegate{
            if(loading||current==null)return;
            delay.Stop();delay.Start();saveError=null;Invalidate();
        };
        delay.Tick+=delegate{SavePending();};
        Place(back,Box(12,13,78,38),15);
        Place(search,Box(62,82,285,26),15);
        Place(list,Box(20,132,350,460),14);
        // The native Windows list box limits each row to 255 physical pixels.
        list.ItemHeight=Math.Min(255,Px(92));
        Place(create,Box(22,619,346,50),16);
        Place(editor,Box(35,126,326,485),16);
        Place(remove,Box(294,634,75,40),14);
        Place(done,Box(300,13,70,38),15);
    }
    protected override void Dispose(bool disposing){if(disposing)delay.Dispose();base.Dispose(disposing);}

    public void Reload(){
        int skipped;
        try{
            notes=store.Load(out skipped);
            warning=skipped==0?null:skipped+" 条备忘录无法读取，原文件已保留";
        }catch(Exception){
            notes=new List<MemoNote>();warning="无法读取备忘录，请检查本机文件权限";
        }
        ShowList();
    }
    void ShowList(){
        delay.Stop();current=null;saveError=null;
        loading=true;editor.Clear();search.Clear();loading=false;
        back.Text="‹  桌面";editor.Visible=done.Visible=remove.Visible=false;
        create.Visible=true;search.Visible=notes.Count>0;
        Filter();
        FocusList();
    }
    public void FocusList(){if(notes.Count>0)list.Focus();else create.Focus();}
    void Filter(){
        string query=search.Text.Trim();
        list.BeginUpdate();
        list.Items.Clear();
        foreach(var note in notes)
            if(note.Text.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(note);
        if(list.Items.Count>0)list.SelectedIndex=0;
        list.EndUpdate();list.Visible=list.Items.Count>0;Invalidate();
    }
    void Edit(MemoNote note){
        current=note;saveError=null;back.Text="‹  列表";
        list.Visible=search.Visible=create.Visible=false;
        loading=true;editor.Text=note.Text;loading=false;
        editor.Visible=done.Visible=true;remove.Visible=notes.Contains(note);
        editor.Focus();editor.Select(editor.TextLength,0);editor.ScrollToCaret();
        Invalidate();
    }
    public bool SavePending(){
        delay.Stop();
        if(current==null)return true;
        string text=editor.Text;
        bool saved=notes.Contains(current);
        saveError=null;
        if(text!=current.Text&&(saved||!String.IsNullOrWhiteSpace(text))){
            string original=current.Text;
            current.Text=text;
            try{
                store.Save(current);
                notes.Remove(current);notes.Insert(0,current);remove.Visible=true;
            }catch(Exception){
                current.Text=original;saveError="未保存，请按 Ctrl + S 重试";
            }
        }
        Invalidate();return saveError==null;
    }
    public bool CanLeave(){
        if(SavePending())return true;
        return MessageBox.Show(FindForm(),"保存失败。要放弃这次修改吗？选择“否”可返回编辑并复制内容。",
            "备忘录",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
    public void Back(){
        if(current==null)home();
        else if(CanLeave())ShowList();
    }
    void ConfirmDelete(){
        if(MessageBox.Show(FindForm(),"确定删除这条备忘录吗？删除后无法恢复。","备忘录",
            MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
            DeleteCurrent();
    }
    void DeleteCurrent(){
        try{store.Delete(current);}
        catch(Exception){MessageBox.Show(FindForm(),"删除失败，原内容已保留。","备忘录");return;}
        notes.Remove(current);ShowList();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape){Back();return true;}
        if(current!=null){
            if(key==(Keys.Control|Keys.S)){SavePending();return true;}
            if(key==(Keys.Control|Keys.Enter)){Back();return true;}
            if(key==(Keys.Control|Keys.A)&&editor.Focused){editor.SelectAll();return true;}
        }else{
            if(key==(Keys.Control|Keys.N)){create.PerformClick();return true;}
            if(key==(Keys.Control|Keys.F)&&search.Visible){search.Focus();search.SelectAll();return true;}
            if(key==Keys.Down&&search.Focused&&list.Visible){list.Focus();return true;}
            if(key==Keys.Enter&&(search.Focused||list.Focused)){
                if(list.SelectedItem!=null)Edit((MemoNote)list.SelectedItem);
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        if(current==null&&search.Visible&&Box(20,69,350,46).Contains(e.Location)){search.Focus();return;}
        if(current!=null&&Box(20,69,350,559).Contains(e.Location)){editor.Focus();return;}
        anchor=e.Location;drag=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(drag&&e.Button==MouseButtons.Left){
            var p=MousePosition;FindForm().Location=new Point(p.X-anchor.X,p.Y-anchor.Y);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e){drag=false;base.OnMouseUp(e);}
}

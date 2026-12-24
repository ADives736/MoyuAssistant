using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    bool managing;
    static string DroppedArchive(IDataObject data){
        var files=data.GetData(DataFormats.FileDrop,false) as string[];
        if(files==null||files.Length!=1)return null;
        var ext=Path.GetExtension(files[0]);
        return String.Equals(ext,".moyu",StringComparison.OrdinalIgnoreCase)||
            String.Equals(ext,".zip",StringComparison.OrdinalIgnoreCase)?files[0]:null;
    }
    bool CanInstall {get{return !moving&&!managing&&!inGame&&!inReader&&!inMemo&&!inClock&&!inWood&&!help;}}
    void EnablePackageDrop(){
        AllowDrop=true;
        DragEnter+=delegate(object sender,DragEventArgs e){
            e.Effect=CanInstall&&DroppedArchive(e.Data)!=null?DragDropEffects.Copy:DragDropEffects.None;
        };
        DragDrop+=delegate(object sender,DragEventArgs e){
            string path=DroppedArchive(e.Data);
            if(!CanInstall||path==null)return;
            BeginInvoke(new Action(delegate{
                if(!CanInstall)return;
                managing=true;
                try{ConfirmInstall(this,path);}finally{managing=false;}
            }));
        };
    }
    void InstallPackage(string path,AppPackage pkg){
        CheckPluginId(pkg.Id);
        var old=FindPlugin(pkg.Id);
        AppPackages.Install(path,appsRoot,pkg);
        ReleaseWindow(old);
        RefreshDesktop(pkg.Id);
    }
    void RemovePackage(string id){
        var plugin=FindPlugin(id);
        if(plugin==null)return;
        AppPackages.Remove(appsRoot,id);
        ReleaseWindow(plugin);
        RefreshDesktop(null);
    }
    void RefreshDesktop(string highlight){
        CancelPress();ScanPlugins();
        if(highlight!=null){
            int index=apps.FindIndex(a=>a.Id==highlight||a.Children!=null&&a.Children.Exists(c=>c.Id==highlight));
            if(index>=0){focusIndex=index;page=apps[index].Slot/(Rows*Columns);}
        }
        if(packageErrors.Count==0)SaveDesktopLayout();
        Invalidate();
    }
    bool ConfirmInstall(Form owner,string path){
        try{
            var pkg=AppPackages.Inspect(path);
            CheckPluginId(pkg.Id);
            var old=FindPlugin(pkg.Id);
            string action=old==null?"安装":"替换";
            string prompt=pkg.Name+"  "+pkg.Version+"\r\n"+pkg.Id+"\r\n\r\n";
            if(old!=null)prompt+="将替换「"+old.Package.Name+"」"+old.Package.Version+"，并关闭其后台窗口。\r\n\r\n";
            prompt+="插件与摸鱼助手在同一进程运行，能访问当前账户的文件。请只安装来源可信的应用。\r\n\r\n确认"+action+"吗？";
            if(MessageBox.Show(owner,prompt,action+"应用",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return false;
            InstallPackage(path,pkg);
            return true;
        }catch(Exception ex){
            MessageBox.Show(owner,ex.Message,"安装失败",MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;
        }
    }
    void ManageApps(){
        if(!CanInstall)return;
        managing=true;
        try{using(var panel=new AppManager(this))panel.ShowDialog(this);}
        finally{managing=false;}
    }
    sealed class AppManager : Form {
        readonly Launcher host;
        readonly ListView list=new ListView();
        readonly Label status=new Label();
        readonly ImageList icons=new ImageList();
        readonly Chip remove;
        public AppManager(Launcher owner){
            host=owner;
            Text="应用管理";Icon=owner.Icon;ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.None;BackColor=Color.White;Font=HostFonts.Face(9.5f);
            int width=Math.Max(360,owner.ClientSize.Width),margin=Ui.Px(16);
            int height=Math.Min(Ui.Px(552),Math.Max(Ui.Px(350),owner.ClientSize.Height-Ui.Px(54)));
            ClientSize=new Size(width,height);
            int inner=width-2*margin;
            var title=new Label{Text="已安装的插件",ForeColor=Navy,Font=HostFonts.Face(13,true),
                Bounds=new Rectangle(margin,margin,inner,Ui.Px(30))};
            var add=new Chip("安装应用包",Choose){Primary=true,Bounds=new Rectangle(width-margin-Ui.Px(105),Ui.Px(11),Ui.Px(105),Ui.Px(34))};
            list.Bounds=new Rectangle(margin,Ui.Px(58),inner,height-Ui.Px(176));
            list.View=View.Details;list.HeaderStyle=ColumnHeaderStyle.Nonclickable;
            list.MultiSelect=false;list.FullRowSelect=true;list.HideSelection=false;list.BorderStyle=BorderStyle.None;
            list.Columns.Add("应用",inner-Ui.Px(172));list.Columns.Add("版本",Ui.Px(80));list.Columns.Add("状态",Ui.Px(70));
            icons.ColorDepth=ColorDepth.Depth32Bit;icons.ImageSize=new Size(Ui.Px(32),Ui.Px(32));
            list.SmallImageList=icons;
            status.Bounds=new Rectangle(margin,height-Ui.Px(109),inner,Ui.Px(48));
            status.ForeColor=Navy;status.AutoEllipsis=true;
            status.Click+=delegate{
                if(host.packageErrors.Count>0&&!remove.Enabled)
                    MessageBox.Show(this,String.Join("\r\n",host.packageErrors),"跳过的应用",MessageBoxButtons.OK,MessageBoxIcon.Information);
            };
            int gap=Ui.Px(8),w=(inner-gap*2)/3,y=height-Ui.Px(50),h=Ui.Px(34);
            var refresh=new Chip("重新扫描",delegate{host.RefreshDesktop(null);Reload();}){Bounds=new Rectangle(margin,y,w,h)};
            remove=new Chip("卸载",Uninstall){Bounds=new Rectangle(margin+w+gap,y,w,h)};
            var done=new Chip("完成",Close){Primary=true,Bounds=new Rectangle(margin+2*(w+gap),y,w,h)};
            CancelButton=done;
            Controls.AddRange(new Control[]{title,add,list,status,refresh,remove,done});
            list.SelectedIndexChanged+=delegate{ShowSelection();};
            AllowDrop=true;
            DragEnter+=delegate(object sender,DragEventArgs e){e.Effect=DroppedArchive(e.Data)==null?DragDropEffects.None:DragDropEffects.Copy;};
            DragDrop+=delegate(object sender,DragEventArgs e){
                var path=DroppedArchive(e.Data);
                if(path!=null)BeginInvoke(new Action(delegate{if(host.ConfirmInstall(this,path))Reload();}));
            };
            Reload();
        }
        void Reload(){
            list.BeginUpdate();list.Items.Clear();icons.Images.Clear();
            foreach(var p in host.plugins){
                using(var pic=new Bitmap(60,60)){
                    using(var g=Graphics.FromImage(pic))PaintPlugin(g,p);
                    icons.Images.Add(pic);
                    var handle=icons.Handle;
                }
                var row=new ListViewItem(new[]{p.Package.Name,p.Package.Version,p.Window==null?"未打开":"已加载"},list.Items.Count);
                row.Tag=p.Package;list.Items.Add(row);
            }
            list.EndUpdate();ShowSelection();
        }
        void ShowSelection(){
            remove.Enabled=list.SelectedItems.Count!=0;
            status.Cursor=Cursors.Default;
            if(remove.Enabled){
                var pkg=(AppPackage)list.SelectedItems[0].Tag;
                status.Text=pkg.Name+"  ·  "+pkg.Id+"\r\n安装相同标识的应用包可更新此应用。";
            }else if(host.packageErrors.Count>0){
                status.Text="已跳过 "+host.packageErrors.Count+" 个异常目录，可点击查看详情。";
                status.Cursor=Cursors.Hand;
            }else status.Text="将 .moyu 或 .zip 应用包拖到这里即可安装。\r\n卸载后保留独立保存的应用数据。";
        }
        void Choose(){
            using(var dialog=new OpenFileDialog{Title="选择应用包",Filter="摸鱼助手应用包|*.moyu;*.zip",RestoreDirectory=true}){
                if(dialog.ShowDialog(this)==DialogResult.OK&&host.ConfirmInstall(this,dialog.FileName))Reload();
            }
        }
        void Uninstall(){
            if(list.SelectedItems.Count==0)return;
            var pkg=(AppPackage)list.SelectedItems[0].Tag;
            if(MessageBox.Show(this,"卸载「"+pkg.Name+"」并删除其安装目录？\r\n\r\n"+pkg.DirectoryPath+
                "\r\n\r\n后台窗口会关闭，独立存档将保留。","卸载应用",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            try{host.RemovePackage(pkg.Id);Reload();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"卸载失败",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        protected override void Dispose(bool disposing){
            if(disposing)icons.Dispose();
            base.Dispose(disposing);
        }
    }
}

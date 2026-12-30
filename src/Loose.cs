namespace GridDesk;

internal sealed class Loose:Window
{
    readonly App app;
    public readonly string FilePath;
    Point? start;
    public Loose(App app,string path,double x,double y)
    {
        this.app=app;FilePath=path;
        Title=Layout.Title(path);ShowInTaskbar=false;ShowActivated=false;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        WindowStartupLocation=WindowStartupLocation.Manual;Left=x;Top=y;Width=96;Height=94;
        Background=Brushes.Transparent;
        Style=(Style)Application.Current.FindResource(typeof(Window));Render();
        MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2){start=null;App.Launch(path);return;}
            start=e.GetPosition(this);CaptureMouse();
        };
        MouseLeftButtonUp+=(_,_)=>{start=null;ReleaseMouseCapture();};
        MouseMove+=(_,e)=>{
            if(start is not Point anchor || e.LeftButton!=MouseButtonState.Pressed || (anchor-e.GetPosition(this)).Length<5)return;
            start=null;ReleaseMouseCapture();
            var data=new DataObject("GridDesk.LoosePath",path);
            bool cancel=false;
            void Cancel(object s,QueryContinueDragEventArgs q){if(q.EscapePressed)cancel=true;}
            QueryContinueDrag+=Cancel;
            var effect=DragDrop.DoDragDrop(this,data,DragDropEffects.Copy|DragDropEffects.Link);
            QueryContinueDrag-=Cancel;
            if(!cancel && effect==DragDropEffects.None && IsVisible && app.State.Loose.Contains(path,Layout.Same))
            {
                var p=Mouse.GetPosition(this);
                var target=new Point(Left+p.X-anchor.X,Top+p.Y-anchor.Y);
                Left=Math.Clamp(target.X,SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-Width);
                Top=Math.Clamp(target.Y,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-Height);
                app.State.Positions[path]=[Left,Top];app.Save();
            }
        };
        MouseRightButtonUp+=(_,e)=>{var menu=Card.FileMenu(app,this,path,null);menu.PlacementTarget=this;menu.IsOpen=true;e.Handled=true;};
        KeyDown+=(_,e)=>{
            if(e.Key==Key.Enter)App.Launch(path);
            else if(e.Key==Key.F2)app.RenameEntry(this,path);
            else if(e.Key==Key.Delete)app.Recycle(this,path);
        };
    }
    public void Render()
    {
        var name=Label(Layout.Title(FilePath),13,Brushes.White,true);
        name.TextAlignment=TextAlignment.Center;name.TextWrapping=TextWrapping.Wrap;name.MaxHeight=38;
        name.Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=4,Opacity=.96};
        var img=Directory.Exists(FilePath)?Visuals.Folder(app.State.Look.FolderColor,38):ShellIcons.For(FilePath,36);
        var panel=new StackPanel{Children={img,name.Gap(0,5)},VerticalAlignment=VerticalAlignment.Center};
        var box=new Border{ToolTip=FilePath,CornerRadius=new CornerRadius(10),Background=Ink("#01000000"),Child=panel,Padding=new Thickness(4)};
        box.MouseEnter+=(_,_)=>box.Background=Ink("#332C4677");
        box.MouseLeave+=(_,_)=>box.Background=Ink("#01000000");
        Content=box;
    }
}

public partial class App
{
    bool testLoose=false;
    #if DEBUG
    internal void TestDesktop(string directory)
    {
        testLoose=true;hideIcons=true;
        for(int i=0;i<Layout.Roots.Length;i++)Layout.Roots[i]=directory;
        Watch();
    }
    #endif
    readonly Dictionary<string,Loose> looseWindows=new(Layout.Same);
    void SyncLoose()
    {
        if(IsPreview && !testLoose)return;
        foreach(var path in looseWindows.Keys.ToList())
        {
            if(!hideIcons || !State.Loose.Contains(path,StringComparer.Ordinal))
            {
                var old=looseWindows[path];looseWindows.Remove(path);old.Close();
            }
            else looseWindows[path].Render();
        }
        if(!hideIcons)return;
        var area=SystemParameters.WorkArea;
        var occupied=widgets.Cast<Window>().Concat(looseWindows.Values)
            .Select(w=>new Rect(w.Left,w.Top,w.Width,w.Height)).ToList();
        foreach(var path in State.Loose.Where(p=>!looseWindows.ContainsKey(p)))
        {
            var rect=new Rect(area.Left+10,area.Top+10,96,94);
            bool saved=State.Positions.TryGetValue(path,out var old) && old is {Length:2} &&
                System.Windows.Forms.Screen.AllScreens.Any(screen=>screen.WorkingArea.Contains((int)old[0]+48,(int)old[1]+45));
            if(saved)rect.Location=new Point(old![0],old[1]);
            if(!saved || occupied.Any(o=>o.IntersectsWith(rect)))
            {
                var rows=Math.Max(1,(int)(area.Height-20)/96);
                for(int i=0;i<rows*(int)(area.Width/98);i++)
                {
                    rect.Location=new Point(area.Left+8+i/rows*98,area.Top+8+i%rows*96);
                    if(!occupied.Any(o=>o.IntersectsWith(rect)))break;
                }
            }
            occupied.Add(rect);
            var w=new Loose(this,path,rect.X,rect.Y);
            looseWindows.Add(path,w);w.Show();
        }
    }
    internal void StateMove(IEnumerable<string> paths,Section g,string? before=null)
    {
        var incoming=paths.ToArray();
        Change(()=>State.Move(incoming,g,before));
    }
    internal void NewFolder(Window owner,Section? section)
    {
        var root=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string name="新建文件夹";
        for(int i=2;Path.Exists(Path.Combine(root,name));i++)name="新建文件夹 ("+i+")";
        var dialog=new NameDialog("新建文件夹",name,section==null?"创建在桌面，稍后可拖入分格。":"创建在桌面并收进「"+section.Name+"」",value=>{
            string path=DesktopFiles.Create(root,value);
            if(section==null)State.Loose.Add(path);
            else State.Move([path],section,section.Paths.FirstOrDefault());
        }){Owner=owner};
        if(dialog.ShowDialog()==true){Board.Query.Clear();Save();Draw();}
    }
    internal void RenameEntry(Window owner,string path)
    {
        bool folder=Directory.Exists(path);
        var ext=folder?"":Path.GetExtension(path);
        string name=folder?Path.GetFileName(path):Path.GetFileNameWithoutExtension(path);
        var dialog=new NameDialog("重命名",name,ext==""?"修改桌面上的实际名称":"保留文件扩展名 "+ext,value=>{
            if(value!=name)State.RenamePath(path,DesktopFiles.Rename(path,value+ext));
        }){Owner=owner};
        if(dialog.ShowDialog()==true){Save();Draw();}
    }
    internal void Recycle(Window owner,string path)
    {
        string note=Directory.Exists(path)?"文件夹及其中的全部内容都会移到回收站。":Path.GetExtension(path).ToLowerInvariant() is ".lnk" or ".url"?"只删除快捷方式，保留指向的原项目。":"这会删除实际文件，可在回收站中恢复。";
        if(MessageBox.Show(owner,$"将「{Path.GetFileName(path)}」移到回收站？\n\n{path}\n\n{note}","删除到回收站",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try
        {
            if(!DesktopFiles.Recycle(path,new WindowInteropHelper(owner).Handle))throw new IOException("操作已取消，或该项目无法移到回收站。");
            State.Remove(path,false);
            history.RemoveAll(s=>{var l=Storage.Decode(s);return l.All.Concat(l.Loose).Contains(path,Layout.Same);});
            Save();Draw();
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"无法移到回收站");}
    }
    Appearance? previewLook;
    internal Appearance CurrentAppearance=>previewLook??State.Look;
    internal void EndPreview()=>previewLook=null;
    internal void Customize(Window owner)
    {
        var dialog=new AppearanceDialog(this){Owner=owner};
        bool accepted;
        try { accepted=dialog.ShowDialog()==true; }
        finally { previewLook=null; }
        if(accepted)Change(()=>State.Look=dialog.Value);
        else Draw();
    }
    internal void Live(Appearance look)
    {
        previewLook=look;
        Skin.Apply(look);
        foreach(Card card in Board.BoardGrid.Children)card.StyleCard(look);
        foreach(var w in widgets)
        {
            if(w.Content is Card card)card.StyleCard(look);
            w.Effects.Restyle(look);
        }
    }
}

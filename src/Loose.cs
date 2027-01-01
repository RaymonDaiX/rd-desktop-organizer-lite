namespace GridDesk;

internal sealed class Loose:Window
{
    readonly App app;
    public readonly string FilePath;
    Point? start;
    Border? folderIcon;
    ShellIconView? shellIcon;
    int folderColor;
    public Loose(App app,string path,double x,double y)
    {
        this.app=app;FilePath=path;
        Title=Layout.Title(path);ShowInTaskbar=false;ShowActivated=false;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        WindowStartupLocation=WindowStartupLocation.Manual;Left=x;Top=y;Width=96;Height=94;
        Background=Brushes.Transparent;
        Style=(Style)Application.Current.FindResource(typeof(Window));Render();
        SourceInitialized+=(_,_)=>WindowEffects.HideFromSwitcher(this);
        Loaded+=(_,_)=>WindowEffects.HideFromSwitcher(this);
        MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2){start=null;App.Launch(path);return;}
            start=e.GetPosition(this);CaptureMouse();
        };
        MouseLeftButtonUp+=(_,_)=>{start=null;ReleaseMouseCapture();};
        MouseMove+=(_,e)=>{
            if(start is not Point anchor || e.LeftButton!=MouseButtonState.Pressed || (anchor-e.GetPosition(this)).Length<5)return;
            start=null;ReleaseMouseCapture();
            var hwnd=new WindowInteropHelper(this).Handle;
            var data=DragData.Create(path,(DesktopDragFormats.Loose,path));
            bool escape=false;Point? dropPoint=null;
            void Guard(object s,QueryContinueDragEventArgs q){
                if(dropPoint!=null)return;
                if(q.EscapePressed || q.Action==DragAction.Cancel){escape=true;return;}
                if((q.KeyStates & DragDropKeyStates.LeftMouseButton)!=0)return;
                if(!IsVisible)return;
                if(!DesktopDrop.TryBlankDesktopAtCursor(hwnd,out int px,out int py))return;
                var screen=new Point(px,py);
                try { dropPoint=PointFromScreen(screen); }
                catch {
                    if(PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
                    {
                        var logical=target.TransformFromDevice.Transform(screen);
                        dropPoint=new Point(logical.X-Left,logical.Y-Top);
                    }
                    else dropPoint=new Point(px-Left,py-Top);
                }
                q.Action=DragAction.Cancel;q.Handled=true;
            }
            PreviewQueryContinueDrag+=Guard;
            app.HoverHold();
            try { DragDrop.DoDragDrop(this,data,DragDropEffects.Copy); }
            finally { PreviewQueryContinueDrag-=Guard; app.HoverRelease(); }
            // Cancel before Explorer receives the FileDrop; use the recorded physical release point converted
            // to WPF logical coordinates, then move the icon relative to the grab anchor.
            if(dropPoint is Point released && !escape && IsVisible && app.State.Loose.Contains(path,Layout.Same))
                app.MoveLooseTo(this,path,Left+released.X-anchor.X,Top+released.Y-anchor.Y);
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
        FrameworkElement img;
        if(Directory.Exists(FilePath))
        {
            folderColor=app.CurrentAppearance.FolderColor;
            shellIcon=null;
            folderIcon=new Border{Child=Visuals.Folder(folderColor,38),HorizontalAlignment=HorizontalAlignment.Center};
            img=folderIcon;
        }
        else
        {
            folderIcon=null;
            shellIcon=ShellIcons.For(FilePath,36,app.CurrentAppearance);
            img=shellIcon;
        }
        var panel=new StackPanel{Children={img,name.Gap(0,5)},VerticalAlignment=VerticalAlignment.Center};
        var box=new Border{ToolTip=FilePath,CornerRadius=new CornerRadius(10),Background=Ink("#01000000"),Child=panel,Padding=new Thickness(4)};
        box.MouseEnter+=(_,_)=>box.Background=Ink("#332C4677");
        box.MouseLeave+=(_,_)=>box.Background=Ink("#01000000");
        Content=box;
    }
    internal void Restyle(Appearance look)
    {
        shellIcon?.Restyle(look);
        if(folderIcon==null || folderColor==look.FolderColor)return;
        folderColor=look.FolderColor;
        folderIcon.Child=Visuals.Folder(folderColor,38);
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
    static LayoutRect WindowRect(Window window)
    {
        double width=window.ActualWidth>0?window.ActualWidth:window.Width;
        double height=window.ActualHeight>0?window.ActualHeight:window.Height;
        if(double.IsNaN(width) || width<=0)width=LoosePlacement.IconWidth;
        if(double.IsNaN(height) || height<=0)height=LoosePlacement.IconHeight;
        return new LayoutRect(window.Left,window.Top,width,height);
    }
    static bool SameTopLeft(LayoutRect a,LayoutRect b)=>
        Math.Abs(a.X-b.X)<0.01 && Math.Abs(a.Y-b.Y)<0.01;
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
        var areas=DesktopAreas.WorkAreas();
        if(areas.Count==0)return;
        var primary=areas[0];
        var widgetRects=widgets.Select(w=>WindowRect(w)).ToList();
        var items=new List<(string Path,Loose? Window,bool HasSaved,LayoutRect Saved,bool Keep)>();
        var keptRects=new List<LayoutRect>();
        // First reserve every saved position that is inside a work area and does not conflict with a card or
        // another already reserved icon. These non-conflicting items are never rearranged.
        foreach(var path in State.Loose)
        {
            looseWindows.TryGetValue(path,out var existing);
            bool hasSaved=false;
            LayoutRect saved=default;
            if(existing!=null)
            {
                saved=WindowRect(existing);hasSaved=true;
            }
            else if(State.Positions.TryGetValue(path,out var old) && old is {Length:2} &&
                double.IsFinite(old[0]) && double.IsFinite(old[1]))
            {
                saved=LoosePlacement.Icon(old[0],old[1]);hasSaved=true;
            }
            bool keep=false;
            if(hasSaved)
            {
                var home=LoosePlacement.AreaAt(areas,saved.CenterX,saved.CenterY);
                if(home is { } area && LoosePlacement.Inside(saved,area)
                    && !LoosePlacement.Collides(saved,widgetRects) && !LoosePlacement.Collides(saved,keptRects))
                {
                    keep=true;keptRects.Add(saved);
                }
            }
            items.Add((path,existing,hasSaved,saved,keep));
        }
        var occupied=new List<LayoutRect>(widgetRects.Count+keptRects.Count);
        occupied.AddRange(widgetRects);occupied.AddRange(keptRects);
        bool dirty=false;
        foreach(var (path,existing,hasSaved,saved,keep) in items)
        {
            if(keep)
            {
                if(existing==null)
                {
                    var kept=new Loose(this,path,saved.X,saved.Y);
                    looseWindows.Add(path,kept);kept.Show();
                }
                continue;
            }
            LayoutRect target;
            if(hasSaved)
            {
                // Off-screen, crossing the taskbar or conflicting: find the nearest free slot without disturbing kept items.
                var home=LoosePlacement.AreaAt(areas,saved.CenterX,saved.CenterY);
                var destination=home is { } containing ? containing : LoosePlacement.NearestArea(areas,saved.CenterX,saved.CenterY);
                target=LoosePlacement.NearestFreeAnywhere(saved,destination,areas,occupied)
                    ?? LoosePlacement.NearestFree(LoosePlacement.Icon(destination.X+8,destination.Y+8),destination,occupied)
                    ?? LoosePlacement.ClampTo(saved with{Width=LoosePlacement.IconWidth,Height=LoosePlacement.IconHeight},destination);
            }
            else
            {
                var desired=LoosePlacement.Icon(primary.X+8,primary.Y+8);
                target=LoosePlacement.NearestFreeAnywhere(desired,primary,areas,occupied)
                    ?? LoosePlacement.ClampTo(desired,primary);
            }
            occupied.Add(target);
            if(existing!=null)
            {
                if(!SameTopLeft(saved,target))
                {
                    existing.Left=target.X;existing.Top=target.Y;
                    State.Positions[path]=[target.X,target.Y];dirty=true;
                }
                continue;
            }
            var w=new Loose(this,path,target.X,target.Y);
            looseWindows.Add(path,w);w.Show();
            if(!hasSaved || !SameTopLeft(saved,target))
            {
                State.Positions[path]=[target.X,target.Y];dirty=true;
            }
        }
        if(dirty)Save();
    }
    internal bool MoveLooseTo(Loose window,string path,double dropX,double dropY)
    {
        if(!State.Loose.Contains(path,Layout.Same) || !window.IsVisible)return false;
        var areas=DesktopAreas.WorkAreas();
        if(areas.Count==0)return false;
        var original=WindowRect(window);
        var desired=LoosePlacement.Icon(dropX,dropY);
        var work=LoosePlacement.AreaAt(areas,desired.CenterX,desired.CenterY)
            ?? LoosePlacement.NearestArea(areas,desired.CenterX,desired.CenterY);
        var obstacles=new List<LayoutRect>();
        foreach(var widget in widgets) obstacles.Add(WindowRect(widget));
        foreach(var pair in looseWindows)
        {
            if(Layout.Same.Equals(pair.Key,path) || !pair.Value.IsVisible)continue;
            obstacles.Add(WindowRect(pair.Value));
        }
        var target=LoosePlacement.ResolveDrag(desired,work,obstacles,original);
        if(SameTopLeft(original,target))return false;
        window.Left=target.X;window.Top=target.Y;
        State.Positions[path]=[target.X,target.Y];
        Save();
        return true;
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
        foreach(var loose in looseWindows.Values)loose.Restyle(look);
        SyncHover();
    }
}

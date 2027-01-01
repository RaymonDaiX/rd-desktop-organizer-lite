using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace GridDesk;

internal sealed class Card : Border
{
    readonly App app;
    readonly Section section;
    readonly Window owner;
    readonly bool widget;
    readonly Border photo=new(){IsHitTestVisible=false,Margin=new Thickness(1)},texture=new(){IsHitTestVisible=false,Margin=new Thickness(1)};
    readonly List<(Border Host,int Size)> folderIcons=[];
    readonly List<ShellIconView> shellIcons=[];
    int folderColor;
    internal void StyleCard(Appearance look)
    {
        photo.Margin=texture.Margin=new Thickness(look.GlassBorder?1:0);
        Visuals.Surface(this,photo,texture,look,widget);
        stroke=BorderBrush;
        UpdateFolderIcons(look.FolderColor);
        foreach(var icon in shellIcons) icon.Restyle(look);
        UpdateClip();
    }
    void UpdateFolderIcons(int color)
    {
        if(color==folderColor)return;
        folderColor=color;
        foreach(var (host,size) in folderIcons) host.Child=Visuals.Folder(color,size);
    }
    void UpdateClip()
    {
        if(widget || ActualWidth<=0 || ActualHeight<=0){Clip=null;return;}
        double radius=CornerRadius.TopLeft;
        Clip=new RectangleGeometry(new Rect(0,0,ActualWidth,ActualHeight),radius,radius);
    }
    readonly UniformGrid tiles=new(){Columns=4,VerticalAlignment=VerticalAlignment.Top};
    public int Slots=3;
    Brush stroke=Skin.Line;
    const string ItemFormat=DesktopDragFormats.Item, SectionFormat=DesktopDragFormats.Section;
    public readonly ScrollViewer Scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    public List<string> Items {get;}
    public bool IsFolded {get;}
    readonly bool collapsed;
    public Card(App app,Window owner,Section section,List<string> items,bool searching=false)
    {
        this.app=app;this.owner=owner;this.section=section;Items=items;
        widget=owner is Widget;
        bool persisted=section.Folded && !searching;
        IsFolded=persisted;
        collapsed=IsFolded;
        var accent=Skin.Marks[section.Color];
        var tint=Ink("#15"+Ui.Colors[section.Color][1..]);
        VerticalAlignment=VerticalAlignment.Top;CornerRadius=new CornerRadius(16);
        if(widget)
        {
            CornerRadius=new CornerRadius(8);
            stroke=Skin.Edge;
            Background=new LinearGradientBrush(System.Windows.Media.Color.FromArgb(105,255,255,255),
                System.Windows.Media.Color.FromArgb(82,235,242,255),70);
            tint=Ink("#26"+Ui.Colors[section.Color][1..]);
        }
        else Background=Brushes.White;
        BorderThickness=new Thickness(1);BorderBrush=stroke;AllowDrop=true;
        var body=new DockPanel();
        Child=new Grid{Children={photo,texture,body}};
        StyleCard(app.CurrentAppearance);
        if(!widget)SizeChanged+=(_,_)=>UpdateClip();
        body.Background=Brushes.Transparent;
        MouseRightButtonUp+=(_,e)=>{
            if(ParentButton(e.OriginalSource)?.Tag is string)return;
            var m=Options();m.Placement=PlacementMode.MousePoint;m.IsOpen=true;e.Handled=true;
        };
        var header=new DockPanel{Height=56,Background=Brushes.Transparent,Cursor=Cursors.SizeAll}.Gap(17,0,10);
        body.Dock(header,System.Windows.Controls.Dock.Top);
        header.Dock(new Border{Width=32,Height=32,CornerRadius=new CornerRadius(10),Background=tint,Child=Icon(section.Kind,19,accent)});
        var more=Btn("more","分格选项",()=>{},size:20);
        more.Click+=(_,_)=>{var m=Options();m.PlacementTarget=more;m.Placement=PlacementMode.Bottom;m.IsOpen=true;};
        header.Dock(Btn(IsFolded?"right":"down",IsFolded?"展开":"折叠",Toggle,size:17),System.Windows.Controls.Dock.Right);
        header.Dock(more,System.Windows.Controls.Dock.Right);
        var title=Label(section.Name,16,Dark,true).Gap(10);title.MaxWidth=155;title.ToolTip=section.Name;
        var count=Label(items.Count.ToString(),12,Muted,true);
        header.Dock(Row(title,new Border{Child=count,Padding=new Thickness(7,1,7,2),CornerRadius=new CornerRadius(8),Background=widget?Skin.Badge:Skin.Field}.Gap(9)));
        header.SizeChanged+=(_,_)=>title.MaxWidth=Math.Max(36,header.ActualWidth-163);
        header.MouseRightButtonUp+=(_,e)=>{var m=Options();m.Placement=PlacementMode.MousePoint;m.IsOpen=true;e.Handled=true;};
        if(widget)
        {
            ((Widget)owner).Effects.AttachHeaderDrag(header,Toggle);
        }
        else DragSource(header,SectionFormat,section.Id,Toggle);
        DragOver+=OnDrag;DragLeave+=(_,_)=>BorderBrush=stroke;Drop+=OnDrop;

        if(collapsed)return;
        // The hint overlays a constant inset. Showing it never changes the icon grid.
        Scroll.Margin=new Thickness(11,0,11,0);
        var viewport=new Grid{ClipToBounds=true,Background=Brushes.Transparent,Children={Scroll}}.Gap(0,0,0,10);
        body.Dock(viewport);
        viewport.PreviewMouseWheel+=(_,e)=>{
            if(Scroll.ScrollableHeight<=0 || e.Delta>0 && Scroll.VerticalOffset<=0 || e.Delta<0 && Scroll.VerticalOffset>=Scroll.ScrollableHeight) return;
            Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset-Math.Sign(e.Delta)*(widget?GridSteps.Row(app.State.Compact):app.State.Compact?44:77));e.Handled=true;
        };
        Scroll.Content=tiles;
        if(items.Count>0)AttachScrollHint(viewport);
        if(items.Count==0)
        {
            var empty=Btn("plus","添加项目",Add,"拖入文件或点击添加");
            empty.VerticalAlignment=VerticalAlignment.Center;empty.HorizontalAlignment=HorizontalAlignment.Center;
            Scroll.VerticalContentAlignment=VerticalAlignment.Center;Scroll.Content=empty;return;
        }
        if(widget)SizeChanged+=(_,_)=>UpdateSize();
        else Scroll.SizeChanged+=(_,_)=>UpdateSize();
        foreach(var p in items) tiles.Children.Add(Tile(p));
    }
    void AttachScrollHint(Grid viewport)
    {
        var offset=new TranslateTransform();
        var hint=new Thumb{
            Template=(ControlTemplate)Application.Current.FindResource("ScrollHint"),
            Width=10,Height=40,Opacity=0,Focusable=false,Cursor=Cursors.Hand,
            IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Top,RenderTransform=offset,Margin=new Thickness(0,0,2,0)
        };
        viewport.Children.Add(hint);
        double travel=0,anchor=0;
        var fade=new DoubleAnimation(.48,0,TimeSpan.FromMilliseconds(210)){
            BeginTime=TimeSpan.FromMilliseconds(580),FillBehavior=FillBehavior.Stop
        };
        fade.Completed+=(_,_)=>{
            if(!hint.IsDragging){hint.Opacity=0;hint.IsHitTestVisible=false;}
        };
        void Show()
        {
            hint.BeginAnimation(OpacityProperty,null);
            hint.IsHitTestVisible=true;
            hint.Opacity=hint.IsDragging?.72:.48;
            if(!hint.IsDragging)hint.BeginAnimation(OpacityProperty,fade);
        }
        Scroll.ScrollChanged+=(_,e)=>{
            if(Scroll.ScrollableHeight<=0 || e.ViewportHeight<=0)
            {
                hint.BeginAnimation(OpacityProperty,null);
                hint.Opacity=0;hint.IsHitTestVisible=false;
                return;
            }
            hint.Height=Math.Clamp(e.ViewportHeight*e.ViewportHeight/e.ExtentHeight,20,Math.Min(44,Math.Max(20,e.ViewportHeight*.48)));
            double pad=Math.Min(10,e.ViewportHeight*.08);
            travel=Math.Max(1,e.ViewportHeight-hint.Height-2*pad);
            offset.Y=pad+travel*e.VerticalOffset/Scroll.ScrollableHeight;
            if(e.VerticalChange!=0 && e.ExtentHeightChange==0 && e.ViewportHeightChange==0)Show();
        };
        hint.DragStarted+=(_,_)=>{
            anchor=Mouse.GetPosition(viewport).Y-Scroll.VerticalOffset*travel/Math.Max(1,Scroll.ScrollableHeight);
            Show();
        };
        hint.DragDelta+=(_,_)=>{
            if(travel>0)Scroll.ScrollToVerticalOffset((Mouse.GetPosition(viewport).Y-anchor)*Scroll.ScrollableHeight/travel);
        };
        hint.DragCompleted+=(_,_)=>Show();
    }
    void Toggle()
    {
        if(owner is Widget w && w.PeekExpanded)
            w.PeekExpanded=false;
        app.HoverManualToggle(owner as Widget);
        app.Change(()=>section.Folded=!section.Folded);
    }
    void Add()
    {
        var picker=new OpenFileDialog{Multiselect=true,DereferenceLinks=false,Title="添加到「"+section.Name+"」",Filter="所有文件|*.*"};
        if(picker.ShowDialog(owner)==true) app.StateMove(picker.FileNames,section);
    }
    internal ContextMenu Options()
    {
        var add=Option("添加已有项目",()=>{},"plus");
        add.Items.Add(Option("添加文件…",Add,"docs"));
        add.Items.Add(Option("添加文件夹…",()=>{
            var d=new OpenFolderDialog{Multiselect=true,Title="选择已有文件夹"};
            if(d.ShowDialog(owner)==true)app.StateMove(d.FolderNames,section);
        },"folder"));
        var sort=Option("排列方式",()=>{},"sort");
        sort.Items.Add(Option("按名称",()=>app.Change(()=>section.Paths=section.Paths.OrderBy(Layout.Title,StringComparer.CurrentCultureIgnoreCase).ToList()),"list"));
        sort.Items.Add(Option("按类型",()=>app.Change(()=>section.Paths=section.Paths.OrderBy(p=>SortRules.Category(p,Directory.Exists(p))).ThenBy(Layout.Title).ToList()),"apps"));
        var menu=Menu(Heading(section.Name+"   /   "+section.Paths.Count+" 个项目"),
            Option("新建文件夹",()=>app.NewFolder(owner,section),"addfolder"),add,
            Heading("当前分格"),Option("编辑分格",()=>app.Edit(owner,section),"edit"),sort,
            Option(IsFolded?"展开分格":"折叠分格",Toggle,IsFolded?"down":"min"));
        if(app.State.Groups.Count>1)menu.Items.Add(Option("移除分格",()=>app.Delete(owner,section),"remove",true));
        menu.Items.Add(Heading("RD-Grid"));
        menu.Items.Add(Option("新建分格",()=>app.Edit(owner),"custom"));
        menu.Items.Add(Option("全局外观",()=>app.Customize(owner),"palette"));
        if(widget)menu.Items.Add(Option("管理桌面",app.ShowBoard,"desktop"));
        menu.Opened+=(_,_)=>app.HoverHold();
        menu.Closed+=(_,_)=>app.HoverRelease();
        return menu;
    }
    internal static ContextMenu FileMenu(App app,Window owner,string path,Section? from)
    {
        var move=Option("移到分格",()=>{},"move");
        foreach(var g in app.State.Groups.Where(g=>g!=from))
            move.Items.Add(Option(g.Name,()=>app.StateMove([path],g),g.Kind));
        move.IsEnabled=move.Items.Count>0;
        var menu=Menu(Heading(Layout.Title(path).Length>20?Layout.Title(path)[..19]+"…":Layout.Title(path)),
            Option("打开",()=>App.Launch(path),"open"),
            Option("打开所在位置",()=>App.Launch(path,true),"folder"),move);
        if(from==null)menu.Items.Add(Option("重命名",()=>app.RenameEntry(owner,path),"edit"));
        else if(Layout.OnDesktop(path))
            menu.Items.Add(Option("放回桌面",()=>app.Change(()=>{app.State.Remove(path,false);app.State.Loose.Add(path);}),"desktop"));
        if(from!=null)menu.Items.Add(Option("仅从分格移除",()=>app.Change(()=>app.State.Remove(path,true),"已移除引用，原文件保持不变"),"remove"));
        menu.Items.Add(Option("删除到回收站",()=>app.Recycle(owner,path),"trash",true));
        menu.Opened+=(_,_)=>app.HoverHold();
        menu.Closed+=(_,_)=>app.HoverRelease();
        return menu;
    }
    void UpdateSize()
    {
        if(widget)
        {
            int count=GridSteps.Columns(ActualWidth,app.State.Compact);
            if(tiles.Columns!=count)tiles.Columns=count;
            return;
        }
        int columns=Math.Max(1,(int)((Scroll.ActualWidth-6)/(app.State.Compact?170:78)));

        tiles.Columns=columns;
        if(app.State.Compact)return;
        double size=Math.Clamp(Math.Floor((Scroll.ActualHeight-3)/Slots),76,109);
        foreach(FrameworkElement e in tiles.Children) e.Height=size;
    }
    FrameworkElement ItemIcon(string path,int size)
    {
        if(Directory.Exists(path))
        {
            var host=new Border{Child=Visuals.Folder(folderColor,size),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            folderIcons.Add((host,size));
            return host;
        }
        var view=ShellIcons.For(path,size,app.CurrentAppearance);
        shellIcons.Add(view);
        return view;
    }
    Button Tile(string path)
    {
        string title=Layout.Title(path);
        var btn=new Button{ToolTip=title+"\n"+path,Tag=path,Height=widget?GridSteps.Row(app.State.Compact):app.State.Compact?44:77,Padding=new Thickness(3),Focusable=true};
        System.Windows.Automation.AutomationProperties.SetName(btn,title);
        var name=Label(title,13,widget?Skin.Text:Skin.Secondary,widget);
        if(app.State.Compact)
        {
            var d=new DockPanel();
            d.Dock(ItemIcon(path,24).Gap(5,0,10));d.Dock(name);
            btn.Content=d;btn.SizeChanged+=(_,_)=>d.Width=Math.Max(35,btn.ActualWidth-10);
        }
        else
        {
            name.TextAlignment=TextAlignment.Center;
            name.TextWrapping=TextWrapping.Wrap;
            name.LineHeight=16;name.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
            name.Height=32;
            var panel=new StackPanel{Children={ItemIcon(path,32),name.Gap(0,6)}};
            btn.SizeChanged+=(_,_)=>panel.Width=Math.Max(25,btn.ActualWidth-7);
            btn.Content=panel;
        }
        DragSource(btn,ItemFormat,path,()=>App.Launch(path));
        btn.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter || e.Key==Key.Space){App.Launch(path);e.Handled=true;}};
        btn.ContextMenu=new ContextMenu();
        btn.ContextMenuOpening+=(_,_)=>btn.ContextMenu=FileMenu(app,owner,path,section);
        return btn;
    }
    static void DragSource(FrameworkElement source,string format,string value,Action open)
    {
        Point? start=null;
        source.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(format==SectionFormat && ParentButton(e.OriginalSource)!=null)return;
            start=e.GetPosition(source);
            if(e.ClickCount==2){start=null;open();e.Handled=true;}
        };
        source.PreviewMouseLeftButtonUp+=(_,_)=>start=null;
        source.PreviewMouseMove+=(_,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed){start=null;return;}
            if(start==null || (start.Value-e.GetPosition(source)).Length<6)return;
            start=null;
            if(source.IsMouseCaptured)source.ReleaseMouseCapture();
            var owner=(Application.Current as App);
            owner?.HoverHold();
            bool fileItem=format==ItemFormat;
            var data=fileItem?DragData.Create(value,(format,value)):new DataObject(format,value);
            var allowed=fileItem?DragDropEffects.Copy:DragDropEffects.Move;
            QueryContinueDragEventHandler? guard=null;
            if(fileItem)
            {
                // Cancel the OLE drop on the real Explorer desktop so items keep the old behavior:
                // no copy is created and the original file is untouched.
                guard=(s,q)=>{
                    if(q.EscapePressed || q.Action==DragAction.Cancel)return;
                    if((q.KeyStates & DragDropKeyStates.LeftMouseButton)!=0)return;
                    var hwnd=Window.GetWindow(source) is { } window?new WindowInteropHelper(window).Handle:IntPtr.Zero;
                    if(!DesktopDrop.IsBlankDesktopAtCursor(hwnd))return;
                    q.Action=DragAction.Cancel;q.Handled=true;
                };
                source.PreviewQueryContinueDrag+=guard;
            }
            try { DragDrop.DoDragDrop(source,data,allowed); }
            finally { if(guard!=null)source.PreviewQueryContinueDrag-=guard; owner?.HoverRelease(); }
        };
    }
    static Button? ParentButton(object? origin)
    {
        while(origin is Visual v)
        {
            if(v is Button b)return b;
            origin=VisualTreeHelper.GetParent(v);
        }
        return null;
    }
    void OnDrag(object sender,DragEventArgs e)
    {
        var allowed=e.AllowedEffects;
        if(e.Data.GetDataPresent(DesktopDragFormats.Loose))
            e.Effects=(allowed & DragDropEffects.Copy)!=0?allowed & DragDropEffects.Copy:allowed & DragDropEffects.Link;
        else if(e.Data.GetDataPresent(ItemFormat) || !widget && e.Data.GetDataPresent(SectionFormat))
            e.Effects=(allowed & DragDropEffects.Move)!=0?allowed & DragDropEffects.Move:allowed & DragDropEffects.Copy;
        else if(e.Data.GetDataPresent(DataFormats.FileDrop))
            e.Effects=(allowed & DragDropEffects.Link)!=0?allowed & DragDropEffects.Link:allowed & DragDropEffects.Copy;
        else e.Effects=DragDropEffects.None;
        BorderBrush=e.Effects==DragDropEffects.None?stroke:Blue;
        e.Handled=true;
    }
    void OnDrop(object sender,DragEventArgs e)
    {
        OnDrag(sender,e);BorderBrush=stroke;
        if(e.Effects==DragDropEffects.None)return;
        AcceptDrop(e.Data,ParentButton(e.OriginalSource)?.Tag as string);
    }
    internal void AcceptDrop(IDataObject data,string? before)
    {
        if(data.GetData(DesktopDragFormats.Loose) is string loose && app.State.Loose.Contains(loose,Layout.Same))
            app.StateMove([loose],section,before);
        else if(data.GetData(ItemFormat) is string path && app.State.All.Contains(path,Layout.Same))
            app.StateMove([path],section,before);
        else if(data.GetData(SectionFormat) is string id && app.State.Groups.FirstOrDefault(g=>g.Id==id) is Section g && g!=section)
            app.Change(()=>{
                int i=app.State.Groups.IndexOf(section);
                app.State.Groups.Remove(g);app.State.Groups.Insert(i,g);
            });
        else if(data.GetData(DataFormats.FileDrop) is string[] files)
            app.StateMove(files.Where(f=>Path.IsPathFullyQualified(f) && !SortRules.IsIgnored(f)),section,before);
    }
}






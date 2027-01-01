namespace GridDesk;

internal partial class Dashboard:Window
{
    readonly App app;
    Button undo=null!,grid=null!,list=null!;
    readonly Dictionary<string,Card> cards=new();
    readonly Dictionary<string,double> memo=new();
    readonly Dictionary<string,NavEntry> nav=new();
    string? filter;
    bool railCompact;
    string navSignature="";

    public Dashboard(App app)
    {
        this.app=app;
        InitializeComponent();
        using(var stream=Application.GetResourceStream(new Uri("pack://application:,,,/GridDesk.ico")).Stream)
        {
            var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            Brand.Source=decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();
            RenderOptions.SetBitmapScalingMode(Brand,BitmapScalingMode.HighQuality);
        }
        Width=Math.Min(Width,SystemParameters.WorkArea.Width-30);
        Height=Math.Min(Height,SystemParameters.WorkArea.Height-30);

        SearchIcon.Content=Ui.Icon("search",16,Skin.Muted);
        StatusIcon.Content=Ui.Icon("tick",15,Ink("#1FAE8B"));
        var clear=new Button{Style=(Style)FindResource("Chrome"),Width=24,Height=24,ToolTip="清空搜索 (Esc)",Content=AutoIcon("close",13)};
        clear.Foreground=Skin.Muted;
        System.Windows.Automation.AutomationProperties.SetName(clear,"清空搜索");
        clear.Click+=(_,_)=>Query.Clear();
        ClearSearch.Content=clear;
        SearchBox.MouseLeftButtonDown+=(_,e)=>{Query.Focus();};

        BuildWindowActions();
        BuildHeaderActions();
        BuildFooterActions();
        BuildFoot();

        Query.TextChanged+=(_,_)=>{
            bool empty=Query.Text.Length==0;
            Prompt.Visibility=Shortcut.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
            ClearSearch.Visibility=empty?Visibility.Collapsed:Visibility.Visible;
            Render();ToTop();
        };
        Query.GotFocus+=(_,_)=>SearchBox.BorderBrush=Skin.Accent;
        Query.LostFocus+=(_,_)=>SearchBox.BorderBrush=Skin.Line;

        Loaded+=(_,_)=>{ApplyResponsive();Render();};
        SizeChanged+=(_,_)=>ApplyResponsive();
        StateChanged+=(_,_)=>Frame.Margin=new Thickness(WindowState==WindowState.Maximized?7:0);
        Viewport.SizeChanged+=(_,_)=>ArrangeCards();
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.K && Keyboard.Modifiers==ModifierKeys.Control){Query.Focus();Query.SelectAll();}
            else if(e.Key==Key.Escape){Query.Clear();Keyboard.ClearFocus();}
            else if(e.Key==Key.F5) app.Refresh();
            else if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control && !Query.IsFocused) app.Undo();
            else if(e.Key==Key.Enter && Query.IsFocused && Query.Text.Trim()!="" && cards.Values.FirstOrDefault()?.Items.FirstOrDefault() is string path) App.Launch(path);
            else return;
            e.Handled=true;
        };
        Closing+=(_,_)=>{if(!app.State.Widgets)app.Save();};
        Closed+=(_,_)=>Application.Current.Shutdown();
    }

    void View(bool compact){app.State.Compact=compact;app.Save();Render();}
    internal void ToTop()=>Viewport.ScrollToTop();
    internal void Status(string message)=>StateLabel.Text=app.Warning??message;

    void Reorganize()
    {
        if(MessageBox.Show(this,"将按用途重建 6 个分格，仅整理格内项目并恢复已移除的引用。未归类的桌面项目会留在原处。现有分格和排序会重置，可按 Ctrl+Z 撤销。\n\n原文件保持在原位置。","自动分格",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK) return;
        Query.Clear();
        app.Change(()=>app.State.Organize(Layout.Scan().Concat(app.State.All.Where(p=>!Layout.OnDesktop(p)))),"已按用途重新分格");
    }

    internal void Render()
    {
        if(filter!=null && !app.State.Groups.Any(g=>g.Id==filter)) filter=null;
        var q=Query.Text.Trim();
        foreach(var pair in cards) memo[pair.Key]=pair.Value.Scroll.VerticalOffset;
        cards.Clear();BoardGrid.Children.Clear();
        foreach(var g in app.State.Groups)
        {
            if(filter!=null && g.Id!=filter) continue;
            var items=g.Paths.Where(p=>q=="" || g.Name.Contains(q,StringComparison.OrdinalIgnoreCase) || Layout.Title(p).Contains(q,StringComparison.OrdinalIgnoreCase) || Path.GetFileName(p).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
            if(q!="" && items.Count==0 && !g.Name.Contains(q,StringComparison.OrdinalIgnoreCase)) continue;
            var card=new Card(app,this,g,items,q!="");
            cards.Add(g.Id,card);
            BoardGrid.Children.Add(card);
            if(q=="" && memo.TryGetValue(g.Id,out double y)) card.Scroll.ScrollToVerticalOffset(y);
        }
        Empty.Visibility=cards.Count==0?Visibility.Visible:Visibility.Collapsed;
        int total=cards.Values.Sum(c=>c.Items.Count);
        if(q!="")
        {
            Headline.Text="搜索结果";
            Counts.Text=$"找到 {total} 个项目 · 分布在 {cards.Count} 个分格";
        }
        else if(filter!=null && app.State.Groups.FirstOrDefault(g=>g.Id==filter) is { } one)
        {
            Headline.Text=one.Name;
            Counts.Text=$"仅显示此分格 · {total} 个项目";
        }
        else
        {
            Headline.Text="我的桌面";
            Counts.Text=$"{cards.Count} 个分格 · {total} 个项目";
        }
        undo.IsEnabled=app.CanUndo;
        var active=Skin.Highlight;
        grid.Background=app.State.Compact?Brushes.Transparent:active;
        list.Background=app.State.Compact?active:Brushes.Transparent;
        grid.Foreground=app.State.Compact?Skin.Muted:Skin.Accent;
        list.Foreground=app.State.Compact?Skin.Accent:Skin.Muted;
        UpdateNav();
        Status(app.Warning??"布局已保存");
        ArrangeCards();
    }

    void ArrangeCards()
    {
        if(Viewport.ActualWidth<10 || Viewport.ActualHeight<10)return;
        double vw=Viewport.ActualWidth,vh=Viewport.ActualHeight;
        double board=Math.Max(0,vw-32);
        int cols=filter!=null||cards.Count==1?1:Math.Clamp((int)(board/320),2,4);
        BoardGrid.ColumnDefinitions.Clear();BoardGrid.RowDefinitions.Clear();
        for(int i=0;i<cols;i++) BoardGrid.ColumnDefinitions.Add(new ColumnDefinition());
        var list=cards.Values.ToList();
        double colWidth=board/cols;
        int perRow=Math.Max(2,(int)((colWidth-16-30)/78));
        var rows=list.Chunk(cols).Select(row=>Math.Clamp(row.Max(c=>(int)Math.Ceiling((double)c.Items.Count/perRow)),2,filter!=null||cards.Count==1?8:4)).ToArray();
        double units=Math.Max(4,rows.Take(2).Sum());
        double unit=app.State.Compact?44:Math.Clamp(Math.Floor((vh-2*88-16)/units),76,109);
        int n=0;
        foreach(var c in list)
        {
            if(n%cols==0) BoardGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            Grid.SetRow(c,n/cols);Grid.SetColumn(c,n%cols);
            int slots=app.State.Compact?3:rows[n/cols];
            c.Slots=slots;
            c.Height=c.IsFolded?58:72+slots*unit;
            c.Margin=new Thickness(8,0,8,16);
            n++;
        }
    }
}

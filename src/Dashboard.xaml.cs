namespace GridDesk;

internal partial class Dashboard:Window
{
    readonly App app;
    readonly Button undo,grid,list;
    readonly Dictionary<string,Card> cards=[];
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
        SearchIcon.Content=Ui.Icon("search",18);
        StatusIcon.Content=Ui.Icon("tick",16,Ink("#169F81"));
        ClearSearch.Content=Btn("close","清空搜索",()=>Query.Clear(),size:15);
        Query.TextChanged+=(_,_)=>{
            bool clear=Query.Text.Length==0;
            Prompt.Visibility=Shortcut.Visibility=clear?Visibility.Visible:Visibility.Collapsed;
            ClearSearch.Visibility=clear?Visibility.Collapsed:Visibility.Visible;Render();ToTop();
        };
        Query.GotFocus+=(_,_)=>SearchBox.BorderBrush=Blue;
        Query.LostFocus+=(_,_)=>SearchBox.BorderBrush=Skin.Line;
        WindowActions.Children.Add(Btn("palette","全局外观",()=>app.Customize(this)).Gap(0,0,5));
        WindowActions.Children.Add(Btn("desktop","分格将独立显示，双击托盘图标可返回",app.ShowWidgets,"桌面模式"));
        WindowActions.Children.Add(new Border{Width=1,Height=18,Background=Skin.Line}.Gap(9,0,10));
        WindowActions.Children.Add(Btn("min","最小化",()=>WindowState=WindowState.Minimized).Gap(3,0,3));
        void Max()=>WindowState=WindowState==WindowState.Normal?WindowState.Maximized:WindowState.Normal;
        WindowActions.Children.Add(Btn("max","最大化 / 还原",Max,size:16).Gap(3,0,3));
        WindowActions.Children.Add(Btn("close","退出 Rd桌面整理",app.Quit,size:19).Gap(3,0,3));
        Actions.Children.Add(Btn("plus","新建分格",()=>{Query.Clear();app.Edit(this);},"新建分格",true,19));
        undo=Btn("undo","撤销上一步  Ctrl+Z",app.Undo);
        Views.Children.Add(undo);
        Views.Children.Add(Btn("refresh","刷新桌面  F5",app.Refresh).Gap(4,0,8));
        Views.Children.Add(new Border{Width=1,Height=16,Background=Skin.Line}.Gap(2,0,10));
        grid=Btn("apps","图标视图",()=>View(false),size:17);
        list=Btn("list","列表视图",()=>View(true),size:18);
        Views.Children.Add(grid);Views.Children.Add(list.Gap(4));
        Loaded+=(_,_)=>Render();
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
    internal void Render()
    {
        var q=Query.Text.Trim();
        var offsets=cards.ToDictionary(k=>k.Key,k=>k.Value.Scroll.VerticalOffset);
        cards.Clear();BoardGrid.Children.Clear();
        foreach(var g in app.State.Groups)
        {
            var items=g.Paths.Where(p=>q=="" || g.Name.Contains(q,StringComparison.OrdinalIgnoreCase) || Layout.Title(p).Contains(q,StringComparison.OrdinalIgnoreCase) || Path.GetFileName(p).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
            if(q!="" && items.Count==0 && !g.Name.Contains(q,StringComparison.OrdinalIgnoreCase)) continue;
            var card=new Card(app,this,g,items,q!="");
            cards.Add(g.Id,card);
            BoardGrid.Children.Add(card);
            if(q=="" && offsets.TryGetValue(g.Id,out double y)) card.Scroll.ScrollToVerticalOffset(y);
        }
        Empty.Text=q!=""?"没有找到匹配的项目":app.State.Groups.Count==0?"还没有分格，点击「新建分格」开始":"没有找到匹配的项目";
        Empty.Visibility=cards.Count==0?Visibility.Visible:Visibility.Collapsed;
        Headline.Text=q==""?"我的桌面":"搜索结果";
        Counts.Text=$"{cards.Count} 个分格   ·   {cards.Values.Sum(c=>c.Items.Count)} 个项目";
        undo.IsEnabled=app.CanUndo;
        var active=Skin.Highlight;
        grid.Background=app.State.Compact?Brushes.Transparent:active;
        list.Background=app.State.Compact?active:Brushes.Transparent;
        Status(app.Warning??"布局已保存");
        ArrangeCards();
    }
    void ArrangeCards()
    {
        if(Viewport.ActualWidth<10)return;
        SearchBox.Width=Math.Clamp(ActualWidth-580,155,375);
        Prompt.Text=SearchBox.Width<250?"搜索项目":"搜索应用、文件或分格";
        Tip.Visibility=ActualWidth>860?Visibility.Visible:Visibility.Collapsed;
        int cols=Math.Clamp((int)(Viewport.ActualWidth/369),2,4);
        BoardGrid.ColumnDefinitions.Clear();BoardGrid.RowDefinitions.Clear();
        for(int i=0;i<cols;i++) BoardGrid.ColumnDefinitions.Add(new ColumnDefinition());
        var rows=cards.Values.Chunk(cols).Select(row=>Math.Clamp(row.Max(c=>
            (int)Math.Ceiling((double)c.Items.Count/Math.Max(2,Math.Floor((Viewport.ActualWidth/cols-56)/82)))),2,4)).ToArray();
        double units=Math.Max(5,rows.Take(2).Sum());
        double unit=Math.Clamp(Math.Floor((Viewport.ActualHeight-2*88-4)/units),76,109);
        if(app.State.Compact) unit=Math.Max(76,Math.Floor((Viewport.ActualHeight-180)/6));
        int n=0;
        foreach(var c in cards.Values)
        {
            if(n%cols==0) BoardGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            Grid.SetRow(c,n/cols);Grid.SetColumn(c,n%cols);
            int slots=app.State.Compact?3:rows[n/cols];
            c.Slots=slots;
            c.Height=c.IsFolded?58:72+slots*unit;c.Margin=new Thickness(9,0,9,16);n++;
        }
    }
}

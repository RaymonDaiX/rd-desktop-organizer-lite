using System.Windows.Data;
using PathShape=System.Windows.Shapes.Path;

namespace GridDesk;

internal partial class Dashboard
{
    sealed class NavEntry
    {
        public Button Button=null!;
        public Border? Indicator;
        public TextBlock? Label;
        public TextBlock? Count;
        public Border? Tile;
        public PathShape IconPath=null!;
        public string Name="";
    }

    static PathShape PathOf(Viewbox icon)=>(PathShape)((Canvas)icon.Child).Children[0];

    static Viewbox AutoIcon(string id,double size=16)
    {
        var icon=Ui.Icon(id,size,Skin.Secondary);
        PathOf(icon).SetBinding(System.Windows.Shapes.Shape.StrokeProperty,
            new Binding("Foreground"){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(Control),1)});
        return icon;
    }

    Button StyledButton(string key,string icon,string label,string hint,Action click,double size=16)
    {
        var button=new Button{Style=(Style)FindResource(key),ToolTip=hint};
        System.Windows.Automation.AutomationProperties.SetName(button,label.Length>0?label:hint);
        if(label.Length==0) button.Content=AutoIcon(icon,size);
        else
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            if(icon.Length>0)
            {
                var glyph=AutoIcon(icon,size);
                glyph.Margin=new Thickness(0,0,6,0);
                row.Children.Add(glyph);
            }
            row.Children.Add(new TextBlock{Text=label,FontSize=button.FontSize,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});
            button.Content=row;
        }
        button.Click+=(_,_)=>click();
        return button;
    }

    Button ChromeButton(string icon,double size,string hint,Action click,bool close=false)
    {
        var button=new Button{Style=(Style)FindResource(close?"ChromeClose":"Chrome"),Content=AutoIcon(icon,size),ToolTip=hint};
        System.Windows.Automation.AutomationProperties.SetName(button,hint);
        button.Click+=(_,_)=>click();
        return button;
    }

    void BuildWindowActions()
    {
        WindowActions.Children.Add(ChromeButton("min",15,"最小化",()=>WindowState=WindowState.Minimized));
        WindowActions.Children.Add(ChromeButton("max",14,"最大化 / 还原",()=>WindowState=WindowState==WindowState.Normal?WindowState.Maximized:WindowState.Normal));
        WindowActions.Children.Add(ChromeButton("close",14,"退出 RD-Grid",app.Quit,true));
    }

    void BuildHeaderActions()
    {
        var seg=new Border{Background=Skin.Field,BorderBrush=Skin.Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(11),Padding=new Thickness(2),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)};
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        grid=new Button{Style=(Style)FindResource("Segment"),Content=AutoIcon("apps",16),ToolTip="网格视图"};
        list=new Button{Style=(Style)FindResource("Segment"),Content=AutoIcon("list",16),ToolTip="列表视图",Margin=new Thickness(2,0,0,0)};
        System.Windows.Automation.AutomationProperties.SetName(grid,"网格视图");
        System.Windows.Automation.AutomationProperties.SetName(list,"列表视图");
        grid.Click+=(_,_)=>View(false);
        list.Click+=(_,_)=>View(true);
        row.Children.Add(grid);row.Children.Add(list);seg.Child=row;
        Actions.Children.Add(seg);

        var auto=StyledButton("Outline","wand","自动分格","按用途重新分类并自动分格",Reorganize,15);
        auto.Margin=new Thickness(0,0,8,0);
        Actions.Children.Add(auto);

        var add=StyledButton("Primary","plus","新建分格","新建一个分格",()=>{Query.Clear();app.Edit(this);},16);
        add.Foreground=Skin.OnAccent;
        Actions.Children.Add(add);
    }

    void BuildFooterActions()
    {
        undo=StyledButton("Ghost","undo","撤销","撤销上一步 (Ctrl+Z)",app.Undo,15);
        undo.Margin=new Thickness(0,0,2,0);
        ViewsHost.Children.Add(undo);
        ViewsHost.Children.Add(StyledButton("Ghost","refresh","刷新","刷新桌面 (F5)",app.Refresh,15));
    }

    void BuildFoot()
    {
        FootNav.Children.Clear();
        FootNav.Children.Add(FootButton("palette","全局外观","全局外观：主题、强调色与分格材质",()=>app.Customize(this)));
        var desk=FootButton("desktop","桌面模式","桌面模式：分格将独立显示在桌面，双击托盘图标可返回",app.ShowWidgets);
        desk.Margin=new Thickness(0,2,0,0);
        FootNav.Children.Add(desk);
    }

    Button FootButton(string icon,string label,string hint,Action click)
    {
        var button=new Button{Style=(Style)FindResource("NavItem"),Height=railCompact?36:34,ToolTip=railCompact?hint:label};
        System.Windows.Automation.AutomationProperties.SetName(button,label);
        var iconView=Ui.Icon(icon,railCompact?18:16,Skin.Secondary);
        if(railCompact) button.Content=iconView;
        else
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            iconView.Margin=new Thickness(11,0,10,0);
            row.Children.Add(iconView);
            row.Children.Add(new TextBlock{Text=label,FontSize=13,Foreground=Skin.Secondary,VerticalAlignment=VerticalAlignment.Center});
            button.Content=row;
        }
        button.Click+=(_,_)=>click();
        return button;
    }

    NavEntry NavButton(string icon,Brush iconBrush,Brush tileBrush,string label,int count,Action click)
    {
        var entry=new NavEntry{Name=label};
        var iconView=Ui.Icon(icon,railCompact?17:15,iconBrush);
        entry.IconPath=PathOf(iconView);
        var button=new Button{Style=(Style)FindResource("NavItem"),Height=railCompact?36:34};
        System.Windows.Automation.AutomationProperties.SetName(button,label);
        button.Click+=(_,_)=>click();
        if(railCompact)
        {
            var tile=new Border{Width=32,Height=32,CornerRadius=new CornerRadius(9),Background=tileBrush,Child=iconView,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            entry.Tile=tile;
            button.Content=tile;
            button.ToolTip=label+" · "+count+" 个项目";
        }
        else
        {
            var content=new Grid{Height=34};
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var indicator=new Border{Width=3,Height=16,CornerRadius=new CornerRadius(1.5),Background=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Center};
            entry.Indicator=indicator;
            var tile=new Border{Width=24,Height=24,CornerRadius=new CornerRadius(7),Background=tileBrush,Child=iconView,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,0,8,0)};
            entry.Tile=tile;
            var text=new TextBlock{Text=label,FontSize=13,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Skin.Secondary};
            entry.Label=text;
            var number=new TextBlock{Text=count.ToString(),FontSize=11.5,VerticalAlignment=VerticalAlignment.Center,Foreground=Skin.Muted,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(6,0,8,0)};
            entry.Count=number;
            Grid.SetColumn(indicator,0);Grid.SetColumn(tile,1);Grid.SetColumn(text,2);Grid.SetColumn(number,3);
            content.Children.Add(indicator);content.Children.Add(tile);content.Children.Add(text);content.Children.Add(number);
            button.Content=content;
            button.ToolTip=label;
        }
        entry.Button=button;
        return entry;
    }

    void BuildNav()
    {
        double offset=NavScroll.VerticalOffset;
        NavList.Children.Clear();
        nav.Clear();
        var all=NavButton("grip",Skin.Accent,Skin.Field,"全部项目",app.State.All.Count(),()=>SetFilter(null));
        nav[""]=all;
        NavList.Children.Add(all.Button);
        if(railCompact)
            NavList.Children.Add(new Border{Height=1,Background=Skin.Line,Margin=new Thickness(8,7,8,7)});
        else
            NavList.Children.Add(new TextBlock{Text="分格",FontSize=10.5,FontWeight=FontWeights.SemiBold,Foreground=Skin.Muted,Margin=new Thickness(12,14,0,6)});
        for(int i=0;i<app.State.Groups.Count;i++)
        {
            var g=app.State.Groups[i];
            int ci=Math.Clamp(g.Color,0,5);
            var tint=Ink("#1F"+Ui.Colors[ci].Substring(1));
            var entry=NavButton(g.Kind,Skin.Marks[ci],tint,g.Name,g.Paths.Count,()=>SetFilter(g.Id));
            nav[g.Id]=entry;
            NavList.Children.Add(entry.Button);
        }
        ApplyNavSelection();
        if(offset>0) Dispatcher.BeginInvoke(new Action(()=>NavScroll.ScrollToVerticalOffset(offset)),DispatcherPriority.Loaded);
    }

    void ApplyNavSelection()
    {
        foreach(var pair in nav)
        {
            string id=pair.Key;
            var entry=pair.Value;
            bool on=id==""?filter==null:filter==id;
            entry.Button.Background=on?Skin.Highlight:(Brush)Brushes.Transparent;
            if(entry.Indicator!=null) entry.Indicator.Background=on?Skin.Accent:(Brush)Brushes.Transparent;
            if(entry.Label!=null)
            {
                entry.Label.Foreground=on?Skin.Text:Skin.Secondary;
                entry.Label.FontWeight=on?FontWeights.SemiBold:FontWeights.Normal;
            }
            if(entry.Count!=null) entry.Count.Foreground=on?Skin.Secondary:Skin.Muted;
            if(id=="") entry.IconPath.Stroke=on?Skin.Accent:Skin.Secondary;
        }
    }

    void UpdateNav()
    {
        string sig=(railCompact?"R":"W")+"|"+string.Join("\u0001",app.State.Groups.Select(g=>g.Id+"\u0002"+g.Name+"\u0002"+g.Kind+"\u0002"+g.Color));
        if(sig!=navSignature){navSignature=sig;BuildNav();return;}
        int total=app.State.All.Count();
        if(nav.TryGetValue("",out var all))
        {
            if(all.Count!=null) all.Count.Text=total.ToString();
            else all.Button.ToolTip="全部项目 · "+total+" 个项目";
        }
        foreach(var g in app.State.Groups)
        {
            if(!nav.TryGetValue(g.Id,out var entry)) continue;
            if(entry.Count!=null) entry.Count.Text=g.Paths.Count.ToString();
            else entry.Button.ToolTip=g.Name+" · "+g.Paths.Count+" 个项目";
        }
        ApplyNavSelection();
    }

    void SetFilter(string? id)
    {
        if(id==filter)
        {
            if(id==null) return;
            filter=null;
        }
        else filter=id;
        Render();
        ToTop();
    }

    void ApplyResponsive()
    {
        if(ActualWidth<1) return;
        bool compact=ActualWidth<900;
        Tip.Visibility=ActualWidth>980?Visibility.Visible:Visibility.Collapsed;
        double target=compact?64:190;
        if(Math.Abs(SidebarColumn.Width.Value-target)<0.5) return;
        railCompact=compact;
        SidebarColumn.Width=new GridLength(target);
        BrandText.Visibility=compact?Visibility.Collapsed:Visibility.Visible;
        BrandHost.Padding=compact?new Thickness(0):new Thickness(15,0,10,0);
        BrandRow.HorizontalAlignment=compact?HorizontalAlignment.Center:HorizontalAlignment.Left;
        BuildFoot();
        navSignature="";
        UpdateNav();
    }
}

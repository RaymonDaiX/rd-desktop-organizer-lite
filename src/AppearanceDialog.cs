using Microsoft.Win32;
using System.Windows.Automation;
using System.Windows.Media.Effects;
using Forms=System.Windows.Forms;

namespace GridDesk;

internal sealed class AppearanceDialog:PanelWindow
{
    internal Appearance Value {get;private set;}
    readonly App app;
    static readonly (string name,string hex)[] Swatch=[
        ("琥珀橙","#FF943F"),("湖蓝","#278CE8"),("靛蓝","#7177EF"),("紫藤","#A56AE4"),("玫红","#E84392"),
        ("珊瑚红","#ED5754"),("金色","#D59122"),("森林绿","#43A35E"),("青碧","#21A4A6"),("岩灰","#83939F")
    ];
    readonly Border sample=new(){BorderThickness=new Thickness(1),Width=272,Height=156}, photo=new(),grain=new();
    readonly Border stage=new(){Width=324,Height=286,CornerRadius=new CornerRadius(16)};
    readonly Border blur=new(){IsHitTestVisible=false};
    readonly StackPanel icons=Row();
    readonly List<Action> updates=[];
    readonly TextBlock accentName=Label("",12,Muted),materialName=Label("",12,Muted),fileName=Label("",12,Muted);
    readonly TextBlock syncStatus=Label("",11.5,Muted);
    readonly ContentControl folders=new();
    readonly StackPanel right=new(){Width=518};
    readonly TextBlock previewLabel=Label("",13,Brushes.White,true);
    readonly Button clear;
    bool updating;
    int folderIndex=-1;
    public AppearanceDialog(App app):base("全局外观","主题与颜色同步到管理窗口、桌面分格和右键菜单",966,"应用")
    {
        this.app=app;Value=app.State.Look;
        Closed+=(_,_)=>app.EndPreview();
        var left=new StackPanel{Width=324};
        var layout=Row(left.Gap(0,0,26),right);
        left.VerticalAlignment=VerticalAlignment.Top;
        var scroll=new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            MaxHeight=Math.Max(320,SystemParameters.WorkArea.Height-235)};
        Contents.Children.Add(scroll);
        if(Width>SystemParameters.WorkArea.Width)
        {
            double ratio=(SystemParameters.WorkArea.Width-110)/layoutWidth;
            Width=SystemParameters.WorkArea.Width-10;
            layout.LayoutTransform=new ScaleTransform(ratio,ratio);
        }
        BuildPreview(left);
        var redrawHint=Label("关闭后保留应用原图标",11,Skin.Secondary);
        redrawHint.VerticalAlignment=VerticalAlignment.Center;
        var redrawHead=new DockPanel();
        redrawHead.Dock(redrawHint,Dock.Right);
        redrawHead.Dock(Label("应用图标重绘",14,Skin.Text,true));
        left.Children.Add(redrawHead.Gap(0,14,0,6));
        left.Children.Add(RedrawToggle("Windows 自带应用",()=>Value.RedrawWindows,v=>Set(Value with{RedrawWindows=v})));
        left.Children.Add(RedrawToggle("第三方应用",()=>Value.RedrawThirdParty,v=>Set(Value with{RedrawThirdParty=v})).Gap(0,4,0,0));
        left.Children.Add(Label("文件夹颜色",14,Dark,true).Gap(0,21,0,9));
        left.Children.Add(folders);
        left.Children.Add(Rule().Gap(0,16,0,16));
        left.Children.Add(Label("分格背景图",14,Dark,true));
        var choose=Btn("image","选择本地图片",SelectFile,"选择图片");
        choose.Background=Skin.Field;
        clear=Btn("close","清除图片",()=>Set(Value with{Picture=""}),size:15);
        fileName.MaxWidth=153;
        left.Children.Add(Row(choose,fileName.Gap(10),clear.Gap(5)).Gap(0,10));
        left.Children.Add(Label("图片仅用于分格，不更改系统壁纸",12,Muted).Gap(0,8));

        var themes=Row();
        foreach(var (id,title) in new[]{("Light","浅色"),("Dark","深色"),("System","跟随系统")})
        {
            var b=Choice(title,164,99,()=>Set(Value with{Theme=id}));
            var label=Label(title,13,Dark,true);label.HorizontalAlignment=HorizontalAlignment.Center;
            label.Margin=new Thickness(0,4,0,0);
            var box=new StackPanel{Children={Miniature(id),label}};
            b.Content=box;
            updates.Add(()=>Select(b,Value.Theme==id));
            themes.Children.Add(b.Gap(0,0,11));
        }
        right.Children.Add(Heading("主题",null));
        right.Children.Add(themes.Gap(0,10,0,12));
        var dark=Choices([("标准",false),("墨黑",true)],()=>Value.Black,b=>Set(Value with{Black=b}),74);
        var darkRow=Line("深色样式",dark);
        updates.Add(()=>{darkRow.IsEnabled=Skin.IsDark;darkRow.Opacity=Skin.IsDark?1:.5;});
        right.Children.Add(darkRow);
        right.Children.Add(Rule().Gap(0,14,0,13));
        right.Children.Add(Heading("强调色",accentName));
        var palette=Row();
        foreach(var (name,hex) in Swatch)
        {
            var btn=Choice(name,39,39,()=>Set(Value with{Accent=hex}));
            var disk=new Border{CornerRadius=new CornerRadius(15),Width=29,Height=29,Background=Ink(hex)};
            var ring=new Border{CornerRadius=new CornerRadius(19),Width=37,Height=37,BorderThickness=new Thickness(1.5),Child=disk};
            btn.Content=ring;btn.BorderThickness=new Thickness(0);
            updates.Add(()=>{
                bool selected=Value.Accent==hex;
                ring.BorderBrush=selected?Skin.Text:Brushes.Transparent;
                disk.Child=selected?Ui.Icon("tick",16,Skin.OnAccent):null;
            });
            palette.Children.Add(btn.Gap(0,0,7));
        }
        var custom=Choice("自定义强调色",39,39,PickAccent);
        custom.Content=new Border{Width=29,Height=29,CornerRadius=new CornerRadius(15),
            Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1),GradientStops={
                new GradientStop(Ink("#F39853").Color,0),new GradientStop(Ink("#D95E9E").Color,.31),
                new GradientStop(Ink("#706DE2").Color,.62),new GradientStop(Ink("#39C5CC").Color,1)}},Child=Ui.Icon("plus",17,Brushes.White)};
        updates.Add(()=>Select(custom,!Swatch.Any(x=>x.hex==Value.Accent)));
        palette.Children.Add(custom);
        right.Children.Add(palette.Gap(0,8));
        right.Children.Add(Rule().Gap(0,14,0,13));
        right.Children.Add(Heading("背景质感",materialName));
        right.Children.Add(Choices([("亚克力","Acrylic"),("毛玻璃","Frosted"),("清透面板","Clear"),("纯色","Solid")],
            ()=>Value.Material,id=>Set(Value with{Material=id}),125).Gap(0,10,0,12));
        right.Children.Add(Line("背景色调",Choices([("默认","Neutral"),("冷调","Cool"),("暖调","Warm"),("强调色","Accent")],
            ()=>Value.Tone,id=>Set(Value with{Tone=id}),77)));
        right.Children.Add(Line("玻璃微光描边",Choices([("开启",true),("关闭",false)],()=>Value.GlassBorder,b=>Set(Value with{GlassBorder=b}),74,"玻璃微光描边")).Gap(0,10,0,0));
        right.Children.Add(Rule().Gap(0,14,0,12));
        var transparency=Adjust("背景不透明度",85,"%",()=>100-Value.Transparency,n=>Set(Value with{Transparency=100-n}),15);
        updates.Add(()=>{transparency.IsEnabled=Value.Material!="Solid";transparency.Opacity=transparency.IsEnabled?1:.45;});
        right.Children.Add(transparency);
        var hoverExpand=Choices([("开启",true),("关闭",false)],()=>Value.HoverExpand,b=>Set(Value with{HoverExpand=b}),74,"悬停展开当前分格");
        right.Children.Add(Line("悬停展开当前分格",hoverExpand).Gap(0,12));
        var hoverHint=Label("鼠标停在未显示完整的分格约 0.3 秒后临时展开当前分格，已折叠分格不展开，移开后恢复",12,Muted);
        hoverHint.TextWrapping=TextWrapping.Wrap;hoverHint.TextTrimming=TextTrimming.None;
        right.Children.Add(hoverHint.Gap(0,6));
        right.Children.Add(Adjust("分格圆角",32," px",()=>Value.Radius,n=>Set(Value with{Radius=n})).Gap(0,12));
        var reset=Btn("undo","恢复默认外观",()=>Set(new Appearance()),"恢复默认");
        reset.HorizontalAlignment=HorizontalAlignment.Left;
        var sync=Btn("refresh","同步 RdDock",SyncFromRdDock,"同步 RdDock",size:15);
        sync.Background=Skin.Field;
        syncStatus.MaxWidth=230;syncStatus.Margin=new Thickness(10,0,0,0);syncStatus.VerticalAlignment=VerticalAlignment.Center;
        Footer.Dock(Row(reset,sync.Gap(8,0),syncStatus));
        Refresh();
    }
    void SyncFromRdDock()
    {
        string? path=RdDockSync.FindConfig();
        if(path==null)
        {
            AppLog.Warn("同步 RdDock 失败：未检测到配置文件");
            SetSyncStatus("未检测到 RdDock 配置文件，请先运行 RdDock 保存一次外观。",true);
            return;
        }
        var mapped=RdDockSync.ReadConfig(path,Value);
        if(mapped==null)
        {
            AppLog.Warn("同步 RdDock 失败：配置无法读取或格式不正确");
            SetSyncStatus("RdDock 配置无法读取或格式不正确。",true);
            return;
        }
        AppLog.Info("同步 RdDock 外观成功");
        Set(mapped);
        SetSyncStatus("已同步 RdDock 外观，点击「应用」保存。",false);
    }
    void SetSyncStatus(string text,bool warn)
    {
        syncStatus.Text=text;
        syncStatus.Foreground=warn?Skin.Danger:Skin.Accent;
        syncStatus.ToolTip=text;
    }
    const double layoutWidth=868;
    static Border Rule()=>new(){Height=1,Background=Skin.Line,Margin=new Thickness(0,0,0,14)};
    static DockPanel Heading(string title,TextBlock? info)
    {
        var line=new DockPanel().Gap(0,0,2);
        if(info!=null)line.Dock(info,Dock.Right);
        line.Dock(Label(title,15,Dark,true));return line;
    }
    static DockPanel Line(string title,FrameworkElement control)
    {
        var line=new DockPanel();
        line.Dock(control,Dock.Right);line.Dock(Label(title,13,Skin.Secondary,true));
        return line;
    }
    static Button Choice(string name,int width,int height,Action action)
    {
        var b=new Button{Width=width,Height=height,Padding=new Thickness(0),ToolTip=name};
        AutomationProperties.SetName(b,name);
        b.Click+=(_,_)=>action();
        return b;
    }
    static void Select(Button b,bool selected)
    {
        b.BorderThickness=new Thickness(selected?2:1);
        b.BorderBrush=selected?Skin.Accent:Skin.Line;
        b.Background=selected?Skin.Highlight:Skin.Field;
    }
    FrameworkElement RedrawToggle(string title,Func<bool> get,Action<bool> set)
    {
        var state=Label("",12,Skin.Secondary,true);
        var toggle=Choice(title,42,22,()=>set(!get()));
        toggle.BorderThickness=new Thickness(0);
        toggle.Background=Brushes.Transparent;
        var control=Row(state.Gap(0,0,7,0),toggle);
        control.VerticalAlignment=VerticalAlignment.Center;
        var line=new DockPanel{Height=32};
        line.Dock(control,Dock.Right);
        var name=Label(title,13,Skin.Text,true);
        name.VerticalAlignment=VerticalAlignment.Center;
        line.Dock(name);
        updates.Add(()=>{
            var on=get();
            toggle.Content=RedrawSwitch(on);
            state.Text=on?"重绘":"原图";
            state.Foreground=on?Skin.Accent:Skin.Secondary;
            AutomationProperties.SetHelpText(toggle,on?"重绘":"原图");
        });
        return line;
    }
    static FrameworkElement RedrawSwitch(bool on)
    {
        var dot=new Border{Width=16,Height=16,CornerRadius=new CornerRadius(8),Background=Skin.OnAccent,
            HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,3,0)};
        return new Border{Width=42,Height=22,CornerRadius=new CornerRadius(11),Background=on?Skin.Accent:Skin.Track,Child=dot};
    }
    StackPanel Choices<T>((string name,T id)[] values,Func<T> current,Action<T> pick,int width,string? prefix=null)
    {
        var row=Row();
        foreach(var (name,id) in values)
        {
            var b=Choice(name,width,35,()=>pick(id));
            if(prefix!=null)AutomationProperties.SetName(b,prefix+" "+name);
            var label=Label(name,13,Dark,true);b.Content=label;
            updates.Add(()=>Select(b,EqualityComparer<T>.Default.Equals(current(),id)));
            row.Children.Add(b.Gap(0,0,6));
        }
        return row;
    }
    DockPanel Adjust(string title,int max,string unit,Func<int> current,Action<int> change,int min=0)
    {
        var label=Label("",13,Skin.Secondary,true);label.Width=56;label.TextAlignment=TextAlignment.Right;
        var slider=new Slider{Width=302,Minimum=min,Maximum=max,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
        AutomationProperties.SetName(slider,title);
        slider.ValueChanged+=(_,_)=>{if(!updating)change((int)slider.Value);};
        updates.Add(()=>{slider.Value=current();label.Text=current()+unit;});
        return Line(title,Row(slider,label).Gap(0,0,6));
    }
    static Grid Miniature(string id)
    {
        var mini=new Grid{Width=146,Height=57,Clip=new RectangleGeometry(new Rect(0,0,146,57),5,5)};
        void Draw(bool dark)
        {
            var bg=Ink(dark?"#181A20":"#E2E5EB");
            var pane=Ink(dark?"#292C33":"#FFFFFF");
            var ink=Ink(dark?"#737883":"#A4ABBA");
            var child=new Canvas{Background=bg,Width=146,Height=57};
            void Block(double x,double y,double w,double h,Brush color,double radius=2,double opacity=1)
            {
                var mark=new Border{Width=w,Height=h,Background=color,CornerRadius=new CornerRadius(radius),Opacity=opacity};
                Canvas.SetLeft(mark,x);Canvas.SetTop(mark,y);child.Children.Add(mark);
            }
            for(int i=0;i<3;i++)Block(9,12+i*9,i==1?16:22,3,ink);
            Block(40,5,100,47,pane,5);
            Block(48,11,84,10,Skin.Accent,4,.25);Block(54,14,42,3,ink);
            Block(54,26,58,3,ink);Block(54,34,34,3,ink);
            Block(107,39,24,7,Skin.Accent,4);
            if(id=="System")child.Clip=new RectangleGeometry(new Rect(dark?73:0,0,73,57));
            mini.Children.Add(child);
        }
        if(id!="Dark")Draw(false);if(id!="Light")Draw(true);
        return mini;
    }
    void BuildPreview(StackPanel left)
    {
        var canvas=new Canvas{Width=324,Height=286};
        canvas.Background=new LinearGradientBrush{StartPoint=new Point(.25,0),EndPoint=new Point(.6,1),GradientStops={
            new GradientStop(Ink("#587FC9").Color,0),new GradientStop(Ink("#CABCE8").Color,.39),
            new GradientStop(Ink("#FFBE8D").Color,.60),new GradientStop(Ink("#677FC1").Color,1)}};
        void Layer(string shape,string a,string b)=>canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(shape),Fill=new LinearGradientBrush(Ink(a).Color,Ink(b).Color,72)});
        Layer("M216 63 A25 25 0 1 1 266 63 A25 25 0 1 1 216 63","#FFFDF2","#FFE2C0");
        Layer("M0 150Q71 84 154 150 T324 105V290H0Z","#A5B5E6","#826CB4");
        Layer("M0 177Q81 118 170 182 T324 146V290H0Z","#7889C8","#5663A1");
        Layer("M0 246C102 240 212 139 324 196V290H0Z","#485BA0","#223B7F");
        Layer("M0 201Q64 213 111 245T324 268V290H0Z","#344883","#12274F");
        var art=new VisualBrush(canvas){Stretch=Stretch.Fill};
        stage.Background=art;
        var previewGrid=new Grid{Clip=new RectangleGeometry(new Rect(0,0,324,286),16,16)};
        blur.Width=272;blur.Height=156;
        var blurred=new Border{Width=324,Height=286,Background=art,Effect=new BlurEffect{Radius=20}};
        blur.Background=new VisualBrush(blurred){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect(26d/324,65d/286,272d/324,156d/286)};
        previewGrid.Children.Add(blur);
        var sampleContent=new StackPanel();
        var header=new DockPanel();
        header.Dock(Ui.Icon("more",19,Skin.Secondary),Dock.Right);
        header.Dock(new Border{Width=26,Height=26,CornerRadius=new CornerRadius(8),Background=Skin.Accent,Child=Ui.Icon("folder",16,Skin.OnAccent)});
        header.Dock(Label("我的项目",15,Dark,true).Gap(9));
        sampleContent.Children.Add(header.Gap(16,13,16));
        sampleContent.Children.Add(icons.Gap(9,22));
        sample.Child=new Grid{Children={photo,grain,sampleContent}};
        previewGrid.Children.Add(sample);
        previewLabel.VerticalAlignment=VerticalAlignment.Bottom;
        previewGrid.Children.Add(previewLabel.Gap(17,0,10,15));
        stage.Child=previewGrid;
        left.Children.Add(stage);
    }
    void PickAccent()
    {
        var c=Skin.Accent.Color;
        using var dialog=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.Color.FromArgb(c.R,c.G,c.B)};
        if(dialog.ShowDialog(new OwnerHandle(new WindowInteropHelper(this).Handle))==Forms.DialogResult.OK)
            Set(Value with{Accent=$"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}"});
    }
    sealed record OwnerHandle(nint Handle):Forms.IWin32Window;
    void SelectFile()
    {
        var picker=new OpenFileDialog{Title="选择背景图",Filter="图片|*.jpg;*.jpeg;*.png;*.bmp;*.webp"};
        if(picker.ShowDialog(this)!=true)return;
        if(Visuals.Picture(picker.FileName)==null){MessageBox.Show(this,"无法读取图片，请选择其他文件。");return;}
        Set(Value with{Picture=picker.FileName});
    }
    void Set(Appearance next)
    {
        if(next==Value)return;
        Value=next;Refresh();
    }
    internal void Refresh()
    {
        if(updating)return;
        updating=true;
        try
        {
            app.Live(Value);
            foreach(var update in updates)update();
            if(folderIndex!=Value.FolderColor)
            {
                folderIndex=Value.FolderColor;
                folders.Content=Swatches(Visuals.Palette,folderIndex,i=>Set(Value with{FolderColor=i}),true);
                icons.Children.Clear();
                foreach(string s in new[]{"设计稿","素材库","已交付"})
                {
                    var label=Label(s,13,Dark,true);label.TextAlignment=TextAlignment.Center;
                    icons.Children.Add(new StackPanel{Width=84,Children={Visuals.Folder(folderIndex,37),label.Gap(0,6)}});
                }
            }
            blur.Visibility=Value.Frost?Visibility.Visible:Visibility.Hidden;
            blur.Opacity=Value.Frost?1:0;
            blur.CornerRadius=new CornerRadius(Value.Radius);
            Visuals.Surface(sample,photo,grain,Value,true,true);
            string material=Value.Material switch{"Frosted"=>"毛玻璃","Acrylic"=>"亚克力","Solid"=>"纯色",_=>"清透面板"};
            previewLabel.Text="实时预览    /    "+(Skin.IsDark?"深色":"浅色")+" · "+material;
            materialName.Text=Value.Material switch{"Frosted"=>"柔和雾面","Acrylic"=>"半透明 · 细颗粒","Solid"=>"不透明",_=>"透明 · 无模糊"};
            accentName.Text=(Swatch.FirstOrDefault(s=>s.hex==Value.Accent).name??"自定义")+"   "+Value.Accent;
            clear.Visibility=string.IsNullOrEmpty(Value.Picture)?Visibility.Collapsed:Visibility.Visible;
            fileName.Text=string.IsNullOrEmpty(Value.Picture)?"未选择图片":Visuals.Picture(Value.Picture)==null?"图片不可用":Path.GetFileName(Value.Picture);
            fileName.ToolTip=Value.Picture;
        }
        finally {updating=false;}
    }
}

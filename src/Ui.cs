using System.Windows.Shapes;
using PathShape=System.Windows.Shapes.Path;
using System.Collections.Concurrent;
using System.Threading;
namespace GridDesk;

internal static class Ui
{
    public static readonly string[] Colors = ["#4966E9","#8B52D9","#159986","#D98923","#288ADE","#DA587A"];
    public static SolidColorBrush Ink(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    public static SolidColorBrush Muted=>Skin.Muted;
    public static SolidColorBrush Blue=>Skin.Accent;
    public static SolidColorBrush Dark=>Skin.Text;
    public static TextBlock Label(string s,double size=14,Brush? color=null,bool bold=false) => new(){
        Text=s, FontSize=size, Foreground=color??Dark, FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis};
    public static StackPanel Row(params UIElement[] items) {
        var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var i in items) row.Children.Add(i);
        return row;
    }
    public static T Gap<T>(this T x,double left,double top=0,double right=0,double bottom=0) where T: FrameworkElement {
        x.Margin=new Thickness(left,top,right,bottom);return x;
    }
    public static void Dock(this DockPanel root,UIElement element,Dock where=System.Windows.Controls.Dock.Left)
    {
        DockPanel.SetDock(element,where);root.Children.Add(element);
    }

    static readonly Dictionary<string,string> Shapes = new(){
        ["ai"]="M12 2 Q13 11 22 12 Q13 13 12 22 Q11 13 2 12 Q11 11 12 2 Z M19 2V7 M16.5 4.5H21.5",
        ["art"]="M3 4 L15 7 21 13 13 21 7 15 Z M3 4 L10 11 M10 12 A2 2 0 1 1 14 12 A2 2 0 1 1 10 12 M15 7 L7 15 M16 19 L19 22 22 19 19 16",
        ["apps"]="M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z",
        ["folder"]="M2 7Q2 4 5 4H9L12 7H19Q22 7 22 10V17Q22 20 19 20H5Q2 20 2 17Z M2 10H22",
        ["docs"]="M5 2H14L20 8V22H5Z M14 2V8H20 M9 12H16 M9 16H14",
        ["play"]="M2 12 A10 10 0 1 1 22 12 A10 10 0 1 1 2 12 M10 8 L16 12 10 16Z",
        ["custom"]="M3 5H21V21H3Z M3 10H21 M10 10V21",
        ["plus"]="M12 4V20 M4 12H20",["search"]="M3 10 A7.5 7.5 0 1 1 18 10 A7.5 7.5 0 1 1 3 10 M16 16L22 22",
        ["desktop"]="M2 4H22V17H2Z M12 17V21 M7 21H17",
        ["min"]="M4 12H20",["max"]="M4 4H20V20H4Z",["close"]="M5 5L19 19 M19 5L5 19",
        ["down"]="M5 9L12 16 19 9",["right"]="M9 5L16 12 9 19",
        ["more"]="M4 12H4.2 M12 12H12.2 M20 12H20.2",
        ["wand"]="M3 18L16 5 20 9 7 22Z M12 9L16 13 M6 2V8 M3 5H9 M19 15V21 M16 18H22",
        ["undo"]="M8 4L2 10 8 16 M2 10H15Q22 10 22 17V20",
        ["tick"]="M4 12L10 18 21 6",["list"]="M3 5H4 M3 12H4 M3 19H4 M9 5H21 M9 12H21 M9 19H21",
        ["refresh"]="M21 4V10H15 M3 20V14H9 M21 10A9 9 0 0 0 4 7 M3 14A9 9 0 0 0 20 17",
        ["palette"]="M12 2C5 2 2 8 2 12A10 10 0 0 0 12 22C15 22 16 20 14 17Q13 14 17 14H19Q22 14 22 11Q22 3 12 2Z M7 11H7.3 M10 7H10.3 M15 7H15.3 M18 10H18.3",
        ["trash"]="M3 6H21 M9 6V3H15V6 M5 6L6 21H18L19 6 M10 10V17 M14 10V17",
        ["remove"]="M3 12A9 9 0 1 1 21 12A9 9 0 1 1 3 12 M8 12H16",
        ["addfolder"]="M2 7Q2 4 5 4H9L12 7H19Q22 7 22 10V17Q22 20 19 20H5Q2 20 2 17Z M12 10V17 M8.5 13.5H15.5",
        ["edit"]="M4 16L16 4Q18 2 20 4T20 8L8 20L3 21Z M14 6L18 10",
        ["open"]="M13 3H21V11 M21 3L11 13 M10 5H4V20H19V14",
        ["move"]="M3 6H11V18H3Z M14 12H22 M18 8L22 12 18 16",
        ["sort"]="M3 5H15 M3 11H12 M3 17H9 M18 7V21 M14 17L18 21 22 17",
        ["image"]="M3 4H21V20H3Z M3 16L9 10 14 15 17 12 21 16 M15 8H16",
        ["grip"]= "M5 5H5.2 M5 12H5.2 M5 19H5.2 M12 5H12.2 M12 12H12.2 M12 19H12.2"
    };
    public static Viewbox Icon(string id,double size=18,Brush? color=null)
    {
        var p=new PathShape{Data=Geometry.Parse(Shapes.GetValueOrDefault(id,Shapes["custom"])),Stroke=color??Muted,
            StrokeThickness=id is "more" or "grip" ? 3.5 : 1.85,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        var canvas=new Canvas{Width=24,Height=24,Children={p}};
        return new Viewbox{Width=size,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center};
    }
    public static Button Btn(string icon,string hint,Action action,string text="",bool primary=false,double size=18)
    {
        var fg=primary?Skin.OnAccent:Skin.Secondary;
        var b=new Button{ToolTip=hint,Height=text==""?30:37,Padding=new Thickness(text==""?5:14,0,text==""?5:14,0),
            Background=primary?Blue:Brushes.Transparent};
        if(text=="") b.Width=30;
        var row=Row();
        if(icon!="") row.Children.Add(Icon(icon,size,fg));
        if(text!="") row.Children.Add(Label(text,14,fg,true).Gap(icon==""?0:7));
        b.Content=row;
        System.Windows.Automation.AutomationProperties.SetName(b,hint);
        b.Click+=(_,_)=>action();
        return b;
    }
    public static MenuItem Heading(string text)=>new(){Style=(Style)Application.Current.FindResource("Caption"),Header=Label(text,12,Muted,true)};
    public static MenuItem Option(string name,Action action,string icon="right",bool danger=false)
    {
        var c=danger?Skin.Danger:Skin.Secondary;
        var m=new MenuItem{Header=name,Icon=Icon(icon,16,c)};
        if(danger)m.Foreground=c;
        m.Click+=(_,_)=>action(); return m;
    }
    public static ContextMenu Menu(params Control[] items)
    {
        var menu = new ContextMenu{FontSize=14,FontFamily=new FontFamily("Microsoft YaHei UI"),Foreground=Dark,Background=Skin.Panel};
        foreach(var i in items) menu.Items.Add(i);
        return menu;
    }
}

internal static class ShellIcons
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Info
    {
        public IntPtr icon;
        public int index;
        public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string title;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path,uint attr,out Info info,uint length,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static readonly Dictionary<string,BitmapSource?> cache=new(Layout.Same);
    static readonly Dictionary<string,AppOrigin> origins=new(Layout.Same);
    static readonly BlockingCollection<string> queue=new();
    static readonly Dictionary<string,List<Action<BitmapSource?,AppOrigin>>> pending=new(Layout.Same);
    public static void Start(Dispatcher dispatcher)
    {
        var thread=new Thread(()=>{
            foreach(var file in queue.GetConsumingEnumerable())
            {
                BitmapSource? bitmap=null;
                try
                {
                    SHGetFileInfo(file,0,out var info,(uint)Marshal.SizeOf<Info>(),0x100);
                    if(info.icon!=IntPtr.Zero)
                    {
                        try
                        {
                            bitmap=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                            bitmap.Freeze();
                        }
                        finally { DestroyIcon(info.icon); }
                    }
                }
                catch(Exception){ bitmap=null; }
                AppOrigin origin=AppOrigin.ThirdParty;
                try { origin=AppOriginResolver.Resolve(file); }
                catch(Exception){ origin=AppOrigin.ThirdParty; }
                dispatcher.BeginInvoke(new Action(()=>{
                    origins[file]=origin;
                    cache[file]=bitmap;
                    if(pending.Remove(file,out var actions)) foreach(var action in actions) action(bitmap,origin);
                }));
            }
        }){IsBackground=true,Name="Shell icons"};
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }
    public static void Clear(){cache.Clear();origins.Clear();}
    public static ShellIconView For(string path,double size,Appearance look)
    {
        var view=new ShellIconView(size,look);
        void Apply(BitmapSource? bmp,AppOrigin origin)=>view.Complete(bmp,origin);
        if(cache.TryGetValue(path,out var source)) Apply(source,origins.TryGetValue(path,out var origin)?origin:AppOrigin.ThirdParty);
        else if(pending.TryGetValue(path,out var list)) list.Add(Apply);
        else { pending[path]=[Apply];queue.Add(path); }
        return view;
    }
}

internal sealed class ShellIconView:Grid
{
    readonly double size;
    BitmapSource? source;
    AppOrigin origin=AppOrigin.ThirdParty;
    Appearance look;
    bool? rendered;
    internal ShellIconView(double size,Appearance look)
    {
        this.size=size;
        this.look=look;
        Width=size;
        Height=size;
        Render(RedrawFor(look));
    }
    bool RedrawFor(Appearance current)=>origin==AppOrigin.Other||(origin==AppOrigin.Windows?current.RedrawWindows:current.RedrawThirdParty);
    internal void Restyle(Appearance look)
    {
        this.look=look;
        var redraw=RedrawFor(look);
        if(rendered==redraw) return;
        Render(redraw);
    }
    internal void Complete(BitmapSource? bmp,AppOrigin from)
    {
        origin=from;
        source=bmp;
        Render(RedrawFor(look));
    }
    void Render(bool redraw)
    {
        rendered=redraw;
        Children.Clear();
        if(redraw)
        {
            var host=IconArt.ShellHost(size);
            IconArt.ApplyShell(host,source,size);
            Children.Add(host);
        }
        else if(source==null) Children.Add(Ui.Icon("docs",size*.8));
        else Children.Add(new Image{Source=source,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
    }
}

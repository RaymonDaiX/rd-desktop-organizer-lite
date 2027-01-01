using Microsoft.Win32;
namespace GridDesk;

internal static class Skin
{
    // Controls created in C# share live brushes. XAML templates resolve the named resources.
    public static readonly SolidColorBrush Text=new(), Secondary=new(), Muted=new(), Line=new(),
        Panel=new(), Canvas=new(), Field=new(), Accent=new(), OnAccent=new(), Highlight=new(),
        Danger=new(), Edge=new(), Badge=new(), ReadableAccent=new(),Track=new();
    public static readonly SolidColorBrush[] Marks=Ui.Colors.Select(_=>new SolidColorBrush()).ToArray();
    public static bool IsDark{get;private set;}
    static (bool dark,bool black,string accent,bool border)? current;
    internal static bool SystemIsDark()
    {
        try{return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is 0;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){return false;}
    }
    internal static Color Mix(Color a,Color b,double f)=>Color.FromRgb(
        (byte)Math.Round(a.R+(b.R-a.R)*f),(byte)Math.Round(a.G+(b.G-a.G)*f),(byte)Math.Round(a.B+(b.B-a.B)*f));
    static double Luminance(Color c)
    {
        double Linear(double x)=>x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);
        return .2126*Linear(c.R/255d)+.7152*Linear(c.G/255d)+.0722*Linear(c.B/255d);
    }
    public static Color Contrast(Color c)=>Luminance(c)>.19?Color.FromRgb(20,23,28):System.Windows.Media.Colors.White;
    public static void Apply(Appearance look,bool? darkSystem=null)
    {
        bool dark=look.Theme=="Dark" || look.Theme=="System" && (darkSystem??SystemIsDark());
        if(current==(dark,look.Black,look.Accent,look.GlassBorder))return;
        current=(dark,look.Black,look.Accent,look.GlassBorder);IsDark=dark;
        bool black=dark && look.Black;
        void Set(SolidColorBrush brush,string light,string deep)=>brush.Color=Ink(dark?deep:light).Color;
        Set(Text,"#192235","#F4F5F7");Set(Secondary,"#425067","#DBDDE2");Set(Muted,"#66738A","#AFB4BF");
        Set(Canvas,"#F3F5F9",black?"#060709":"#1E2025");Set(Panel,"#FFFFFF",black?"#131416":"#292C32");
        Set(Field,"#F1F3F8",black?"#222327":"#363940");Set(Line,"#DEE3EC",black?"#303136":"#40434B");
        Set(Edge,"#68FFFFFF","#24FFFFFF");if(!look.GlassBorder)Edge.Color=System.Windows.Media.Colors.Transparent;
        Set(Badge,"#B9FFFFFF","#45000000");Set(Track,"#DCE1EA","#50535B");
        Set(Danger,"#C73746","#FF8D92");
        Accent.Color=Ink(look.Accent).Color;
        OnAccent.Color=Contrast(Accent.Color);
        Highlight.Color=Mix(Panel.Color,Accent.Color,dark?.22:.15);
        ReadableAccent.Color=Mix(Accent.Color,Text.Color,dark?.22:.34);
        for(int i=0;i<Marks.Length;i++)Marks[i].Color=Mix(Ink(Ui.Colors[i]).Color,Text.Color,dark?.44:.09);
        var res=Application.Current.Resources;
        void Put(string key,SolidColorBrush b)=>res[key]=b.Clone();
        Put("Text",Text);Put("Secondary",Secondary);Put("Muted",Muted);Put("Panel",Panel);Put("Canvas",Canvas);
        Put("Field",Field);Put("Line",Line);Put("Edge",Edge);Put("Accent",Accent);Put("Highlight",Highlight);Put("Track",Track);
        foreach(var (key,opacity) in new[]{("Hover",.13),("Focus",.23),("Press",.30)})
            res[key]=new SolidColorBrush(Accent.Color){Opacity=opacity};
    }
    public static Color Tint(Appearance look)
    {
        var color=Panel.Color;
        return look.Tone switch{
            "Accent"=>Mix(color,Accent.Color,IsDark?.23:.16),
            "Warm"=>Mix(color,Color.FromRgb(243,163,96),IsDark?.16:.14),
            "Cool"=>Mix(color,Color.FromRgb(88,147,255),IsDark?.18:.13),
            _=>color
        };
    }
}

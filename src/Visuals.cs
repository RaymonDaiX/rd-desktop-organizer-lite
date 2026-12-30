using System.Windows.Shapes;
namespace GridDesk;
internal static class Visuals
{
    internal static readonly string[] Palette=["#3887F6","#8055E9","#0BA990","#EE9828","#E35D81","#617594"];
    public static FrameworkElement Folder(int color,double size)
    {
        var canvas=new Canvas{Width=64,Height=60};
        var c=Ink(Palette[color]).Color;
        Color Mix(byte k)=>System.Windows.Media.Color.FromRgb((byte)(c.R+(255-c.R)*k/255),(byte)(c.G+(255-c.G)*k/255),(byte)(c.B+(255-c.B)*k/255));
        void Draw(string d,Brush fill,Brush? edge=null)
        {
            canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(d),Fill=fill,Stroke=edge,StrokeThickness=1.4});
        }
        Draw("M3 15Q3 8 10 8H22Q25 8 28 11L32 15H54Q61 15 61 22V46Q61 53 54 53H10Q3 53 3 46Z",new LinearGradientBrush(Mix(70),c,85));
        Draw("M8 21Q8 18 12 18H52Q56 18 56 21V38H8Z",Ink("#DEFFFFFF"));
        Draw("M2 31Q1 24 9 24H55Q63 24 62 31L60 48Q59 54 53 54H11Q5 54 4 48Z",new LinearGradientBrush(Mix(124),c,76),Ink("#55FFFFFF"));
        Draw("M12 28H50L12 30Z",Ink("#56FFFFFF"));
        return new Viewbox{Width=size*1.08,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center};
    }
    static string? previous;
    static ImageSource? bitmap;
    public static ImageSource? Picture(string? path)
    {
        if(string.IsNullOrEmpty(path))return null;
        if(previous==path && bitmap!=null)return bitmap;
        try
        {
            using var input=File.OpenRead(path);
            var source=new BitmapImage();
            source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;source.DecodePixelWidth=1280;
            source.StreamSource=input;source.EndInit();source.Freeze();
            previous=path;bitmap=source;return source;
        }
        catch(Exception e) when(e is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException or FileFormatException or COMException or InvalidOperationException){return null;}
    }
    static ImageBrush? grain;
    static ImageBrush Grain()
    {
        if(grain!=null)return grain;
        var random=new Random(829);
        var pixels=new byte[96*96];random.NextBytes(pixels);
        var image=BitmapSource.Create(96,96,96,96,PixelFormats.Gray8,null,pixels,96);
        grain=new ImageBrush(image){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,96,96)};
        grain.Freeze();return grain;
    }
    public static void Surface(Border host,Border photo,Border texture,Appearance look,bool widget,bool preview=false)
    {
        host.CornerRadius=new CornerRadius(look.Radius);
        photo.CornerRadius=texture.CornerRadius=new CornerRadius(Math.Max(0,look.Radius-1));
        var pic=Picture(look.Picture);
        var tint=Skin.Tint(look);
        double alpha=1-look.Transparency/100d;
        bool acrylic=look.Material=="Acrylic";
        bool frosted=look.Material=="Frosted";
        double opacity=look.Material switch{
            "Solid"=>1,
            "Frosted"=>.35+.65*alpha,
            "Acrylic"=>.09+.91*alpha,
            _=>alpha
        };
        if(!widget)opacity=.60+opacity*.40;
        if(acrylic)
        {
            var sheen=Skin.Mix(tint,System.Windows.Media.Colors.White,Skin.IsDark?.085:.04);
            var shade=Skin.Mix(tint,Skin.Accent.Color,Skin.IsDark?.055:.033);
            host.Background=new LinearGradientBrush(sheen,shade,64){Opacity=opacity};
        }
        else host.Background=new SolidColorBrush(tint){Opacity=opacity};
        photo.Background=pic==null?null:new ImageBrush(pic){Stretch=Stretch.UniformToFill};
        photo.Opacity=pic==null?0:(widget?.50:.30)*opacity;
        texture.Background=acrylic || frosted?Grain():null;
        texture.Opacity=acrylic?(widget?.034:.018):.012;
        if(preview || widget)host.BorderBrush=Skin.Edge;
    }
}

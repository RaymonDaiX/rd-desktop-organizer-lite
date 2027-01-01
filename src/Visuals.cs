using System.Windows.Shapes;
namespace GridDesk;
internal static class Visuals
{
    internal static readonly string[] Palette=["#3A7DFF","#7A5AF0","#0EAE9C","#F59B2D","#EF5D8B","#647FA8"];
    public static FrameworkElement Folder(int color,double size)=>FolderArt.Create(color,size);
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
        grain=new ImageBrush(image){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,96,96),Opacity=.034};
        grain.Freeze();return grain;
    }
    internal static double SurfaceAlpha(Appearance look)
    {
        var p=Math.Clamp((100-look.Transparency)/100d,.15,.85);
        return look.Material switch{
            "Solid"=>1,
            "Frosted"=>.22+.58*p,
            "Acrylic"=>.10+.62*p,
            "Clear"=>.22+.50*p,
            _=>.48
        };
    }
    public static void Surface(Border host,Border photo,Border texture,Appearance look,bool widget,bool preview=false)
    {
        host.CornerRadius=new CornerRadius(look.Radius);
        photo.CornerRadius=texture.CornerRadius=new CornerRadius(Math.Max(0,look.Radius-1));
        // 与 RdDock 的 GrainLayer Margin="1" 一致：颗粒与背景图不压盖 1px 微光描边，无边框时铺满。
        photo.Margin=texture.Margin=new Thickness(look.GlassBorder?1:0);
        var pic=Picture(look.Picture);
        var tint=Skin.Tint(look);
        bool acrylic=look.Material=="Acrylic";
        bool frosted=look.Material=="Frosted";
        double opacity=SurfaceAlpha(look);
        var image=pic==null?null:new ImageBrush(pic){Stretch=Stretch.UniformToFill};

        if(acrylic)
        {
            var sheen=Skin.Mix(tint,System.Windows.Media.Colors.White,Skin.IsDark?.085:.12);
            var shade=Skin.Mix(tint,Skin.Accent.Color,Skin.IsDark?.055:.04);
            host.Background=new LinearGradientBrush(sheen,shade,64){Opacity=opacity};
        }
        else host.Background=new SolidColorBrush(tint){Opacity=opacity};
        photo.Background=image;
        photo.Opacity=image==null?0:(widget?.50:preview?.30:.16)*opacity;
        texture.Background=acrylic || frosted?Grain():null;
        texture.Opacity=acrylic?.034:(frosted?.012:0);
        host.BorderBrush=Skin.Edge;
    }
}

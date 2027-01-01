using System.Windows.Shapes;
using ShapePath=System.Windows.Shapes.Path;

namespace GridDesk;

internal static class IconPaint
{
    internal static Color Hex(string s)
    {
        s=s.TrimStart('#');
        if(s.Length==8) return Color.FromArgb(
            Convert.ToByte(s.Substring(0,2),16),Convert.ToByte(s.Substring(2,2),16),
            Convert.ToByte(s.Substring(4,2),16),Convert.ToByte(s.Substring(6,2),16));
        return Color.FromRgb(
            Convert.ToByte(s.Substring(0,2),16),Convert.ToByte(s.Substring(2,2),16),Convert.ToByte(s.Substring(4,2),16));
    }
    internal static Color Mix(Color a,Color b,double t)
    {
        t=Math.Clamp(t,0,1);
        return Color.FromRgb(
            (byte)Math.Clamp(Math.Round(a.R+(b.R-a.R)*t),0,255),
            (byte)Math.Clamp(Math.Round(a.G+(b.G-a.G)*t),0,255),
            (byte)Math.Clamp(Math.Round(a.B+(b.B-a.B)*t),0,255));
    }
    internal static Color Shade(Color c,double t)
    {
        t=Math.Clamp(t,0,1);
        byte Ch(byte v,double k)=>(byte)Math.Clamp(Math.Round(v*k),0,255);
        return Color.FromRgb(Ch(c.R,1-t*.92),Ch(c.G,1-t),Ch(c.B,1-t*.82));
    }
    internal static LinearGradientBrush Grad(double angle,params (double Offset,Color Tint)[] stops)
    {
        double rad=angle*Math.PI/180,dx=Math.Cos(rad),dy=Math.Sin(rad);
        var brush=new LinearGradientBrush{
            StartPoint=new Point(.5-dx*.5,.5-dy*.5),
            EndPoint=new Point(.5+dx*.5,.5+dy*.5)};
        foreach(var stop in stops) brush.GradientStops.Add(new GradientStop(stop.Tint,stop.Offset));
        brush.Freeze();
        return brush;
    }
    internal static SolidColorBrush Solid(Color c)
    {
        var brush=new SolidColorBrush(c);brush.Freeze();return brush;
    }
    internal static T Frozen<T>(T value) where T:Freezable
    {
        value.Freeze();return value;
    }
    internal static Geometry Geo(string data)
    {
        var geometry=Geometry.Parse(data);geometry.Freeze();return geometry;
    }
}

internal static class FolderArt
{
    sealed class FolderSkin
    {
        public Brush Back=null!,Front=null!,Extrude=null!,Swash=null!,Bottom=null!,Rim=null!,Bevel=null!;
    }
    static readonly FolderSkin?[] skins=new FolderSkin?[6];

    static readonly Geometry BackGeo=IconPaint.Geo("M 4,15.5 C 4,10 7.2,6.8 12.8,6.8 H 23.6 C 26.2,6.8 28.2,7.7 30.2,9.8 L 33.8,13.6 C 35.2,15.1 37.2,16 39.8,16 H 51.5 C 56.8,16 60,19.2 60,24.6 V 45 C 60,49.2 57.2,51.6 53,51.6 H 10.2 C 6.2,51.6 4,49.4 4,45.4 Z");
    static readonly Geometry FrontGeo=IconPaint.Geo("M 2.8,30.2 C 2.8,26.3 4.55,23.8 8.9,23.3 C 23.4,21.65 37.8,20.3 52.3,19.2 C 56.3,18.9 60.4,21.6 61,25.5 L 61.4,45.6 C 61.6,50.2 58.2,53.4 53.4,53.4 H 10.4 C 5.9,53.4 2.6,50.4 2.6,45.8 Z");
    static readonly Geometry BevelGeo=IconPaint.Geo("M 12.6,8.25 H 22.8 C 24.9,8.25 26.6,9.15 28.2,10.8 L 32.3,14.95");
    static readonly Geometry RimGeo=IconPaint.Geo("M 10.2,24.15 C 23.4,22.55 37.7,21.2 51.6,20.05");
    static readonly Geometry SwashGeo=IconPaint.Geo("M 4.4,37.5 C 5.3,28.8 9.6,24.7 18.2,23.35 L 36.8,21.15 C 26.4,25.2 14.5,30.8 8.1,42.8 Z");
    static readonly Geometry SheetGeo=IconPaint.Geo("M 27.5,13.4 Q 27.5,10.2 30.7,10.2 H 50.3 Q 53.5,10.2 53.5,13.4 V 36 H 27.5 Z");
    static readonly Geometry SheetLinesGeo=IconPaint.Geo("M 32.2,15.0 H 47.6 M 32.2,18.0 H 42.6");
    static readonly Geometry BottomShadeGeo=IconPaint.Geo("M 0,41 H 64 V 58 H 0 Z");

    static readonly Transform SheetTilt=IconPaint.Frozen(new RotateTransform(-5,40.5,23));
    static readonly Transform ExtrudeShift=IconPaint.Frozen(new TranslateTransform(.2,1.75));
    static readonly Transform SheetShadowShift=IconPaint.Frozen(new TranslateTransform(.5,1.1));

    static readonly Brush SheetFill=IconPaint.Grad(64,(0,IconPaint.Hex("#FFFFFF")),(.55,IconPaint.Hex("#F5F8FD")),(1,IconPaint.Hex("#DDE7F6")));
    static readonly Brush SheetEdge=IconPaint.Solid(IconPaint.Hex("#8A7E99BD"));
    static readonly Brush SheetLine=IconPaint.Solid(IconPaint.Hex("#DCC9D7EA"));
    static readonly Brush SheetShadow=IconPaint.Solid(IconPaint.Hex("#330B1638"));
    static readonly Brush Ground=BuildGround();

    static Brush BuildGround()
    {
        var brush=new RadialGradientBrush{Center=new Point(.5,.5),GradientOrigin=new Point(.5,.5),RadiusX=.5,RadiusY=.5};
        brush.GradientStops.Add(new GradientStop(IconPaint.Hex("#3D071026"),0));
        brush.GradientStops.Add(new GradientStop(IconPaint.Hex("#1A071026"),.55));
        brush.GradientStops.Add(new GradientStop(IconPaint.Hex("#00071026"),1));
        brush.Freeze();
        return brush;
    }
    static FolderSkin BuildSkin(Color c)
    {
        var s=new FolderSkin();
        s.Back=IconPaint.Grad(64,
            (0,IconPaint.Mix(c,global::System.Windows.Media.Colors.White,.14)),
            (.55,IconPaint.Mix(c,global::System.Windows.Media.Colors.White,.02)),
            (1,IconPaint.Shade(c,.22)));
        s.Front=IconPaint.Grad(64,
            (0,IconPaint.Mix(c,global::System.Windows.Media.Colors.White,.46)),
            (.32,IconPaint.Mix(c,global::System.Windows.Media.Colors.White,.20)),
            (.62,c),
            (1,IconPaint.Shade(c,.22)));
        s.Extrude=IconPaint.Grad(90,(0,IconPaint.Shade(c,.34)),(1,IconPaint.Shade(c,.52)));
        s.Swash=IconPaint.Grad(72,(0,IconPaint.Hex("#66FFFFFF")),(.55,IconPaint.Hex("#1FFFFFFF")),(1,IconPaint.Hex("#00FFFFFF")));
        s.Bottom=IconPaint.Grad(90,(0,IconPaint.Hex("#000A1235")),(.35,IconPaint.Hex("#140A1235")),(1,IconPaint.Hex("#5C0A1235")));
        s.Rim=IconPaint.Grad(64,(0,IconPaint.Hex("#8CFFFFFF")),(.5,IconPaint.Hex("#52FFFFFF")),(1,IconPaint.Hex("#1FFFFFFF")));
        s.Bevel=IconPaint.Grad(64,(0,IconPaint.Hex("#66FFFFFF")),(1,IconPaint.Hex("#2EFFFFFF")));
        return s;
    }
    static FolderSkin Skin(int index)
    {
        index=Math.Clamp(index,0,Math.Min(skins.Length,Visuals.Palette.Length)-1);
        lock(skins)
        {
            return skins[index]??=BuildSkin(IconPaint.Hex(Visuals.Palette[index]));
        }
    }
    static ShapePath Stroke(Geometry data,Brush brush,double thickness=1.3)=>new(){
        Data=data,Stroke=brush,StrokeThickness=thickness,
        StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};

    public static FrameworkElement Create(int color,double size)
    {
        var skin=Skin(color);
        var canvas=new Canvas{Width=64,Height=60};

        var shadow=new Ellipse{Width=49,Height=5.8,Fill=Ground};
        Canvas.SetLeft(shadow,7.5);Canvas.SetTop(shadow,51.6);
        canvas.Children.Add(shadow);

        canvas.Children.Add(new ShapePath{Data=BackGeo,Fill=skin.Back});
        canvas.Children.Add(Stroke(BevelGeo,skin.Bevel));

        var sheet=new Canvas{Width=64,Height=60,RenderTransform=SheetTilt};
        sheet.Children.Add(new ShapePath{Data=SheetGeo,Fill=SheetShadow,RenderTransform=SheetShadowShift});
        sheet.Children.Add(new ShapePath{Data=SheetGeo,Fill=SheetFill,Stroke=SheetEdge,StrokeThickness=1,StrokeLineJoin=PenLineJoin.Round});
        sheet.Children.Add(new ShapePath{Data=SheetLinesGeo,Stroke=SheetLine,StrokeThickness=1.2,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        canvas.Children.Add(sheet);

        canvas.Children.Add(new ShapePath{Data=FrontGeo,Fill=skin.Extrude,RenderTransform=ExtrudeShift});
        canvas.Children.Add(new ShapePath{Data=FrontGeo,Fill=skin.Front});
        canvas.Children.Add(new ShapePath{Data=SwashGeo,Fill=skin.Swash});
        canvas.Children.Add(new ShapePath{Data=BottomShadeGeo,Fill=skin.Bottom,Clip=FrontGeo});
        canvas.Children.Add(Stroke(RimGeo,skin.Rim));

        return new Viewbox{Width=size*1.08,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center};
    }
}

internal static class IconArt
{
    const double PlatePadding=.15;
    static readonly Dictionary<(double Size,double Inset),Geometry> squircleCache=new();

    static readonly Geometry DocBodyGeo=IconPaint.Geo("M 6.8,2.6 H 13.4 V 8.3 Q 13.4,8.7 13.8,8.7 H 19.4 V 19.5 Q 19.4,21.4 17.5,21.4 H 6.5 Q 4.6,21.4 4.6,19.5 V 4.5 Q 4.6,2.6 6.8,2.6 Z");
    static readonly Geometry DocFoldGeo=IconPaint.Geo("M 13.4,2.6 V 8.3 Q 13.4,8.7 13.8,8.7 H 19.4 Z");
    static readonly Geometry DocLinesGeo=IconPaint.Geo("M 8.1,12.7 H 15.9 M 8.1,16.2 H 13.4");

    static readonly Brush RimLight=IconPaint.Grad(64,
        (0,IconPaint.Hex("#FFFFFFFF")),(.42,IconPaint.Hex("#BDFFFFFF")),
        (.72,IconPaint.Hex("#7092A2BA")),(1,IconPaint.Hex("#A07083A0")));
    static readonly Brush RimDark=IconPaint.Grad(64,
        (0,IconPaint.Hex("#B3FFFFFF")),(.48,IconPaint.Hex("#42FFFFFF")),(1,IconPaint.Hex("#1AFFFFFF")));
    static readonly Brush RimBleed=IconPaint.Grad(64,
        (0,IconPaint.Hex("#E6FFFFFF")),(.30,IconPaint.Hex("#66FFFFFF")),(.55,IconPaint.Hex("#14FFFFFF")),
        (.76,IconPaint.Hex("#2E0B1224")),(1,IconPaint.Hex("#800B1224")));
    static readonly Brush FallbackPlate=IconPaint.Grad(64,
        (0,IconPaint.Hex("#FDFEFF")),(.55,IconPaint.Hex("#F1F5FB")),(1,IconPaint.Hex("#DCE4F0")));
    static readonly Brush DocBody=IconPaint.Grad(64,(0,IconPaint.Hex("#7688A4")),(1,IconPaint.Hex("#46556E")));
    static readonly Brush DocFold=IconPaint.Solid(IconPaint.Hex("#B9C6D9"));
    static readonly Brush DocLine=IconPaint.Solid(IconPaint.Hex("#E6F4F8FF"));

    static Geometry Squircle(double size,double inset)
    {
        var key=(Math.Round(size,2),Math.Round(inset,2));
        lock(squircleCache)
        {
            if(squircleCache.TryGetValue(key,out var cached)) return cached;
            double c=size/2,a=Math.Max(.1,c-inset);
            const int steps=72;
            const double power=4.6;
            var geometry=new StreamGeometry();
            using(var context=geometry.Open())
            {
                for(int i=0;i<steps;i++)
                {
                    double t=2*Math.PI*i/steps,ct=Math.Cos(t),st=Math.Sin(t);
                    var point=new Point(
                        c+a*Math.Sign(ct)*Math.Pow(Math.Abs(ct),2/power),
                        c+a*Math.Sign(st)*Math.Pow(Math.Abs(st),2/power));
                    if(i==0) context.BeginFigure(point,true,true);
                    else context.LineTo(point,true,false);
                }
            }
            geometry.Freeze();
            squircleCache[key]=geometry;
            return geometry;
        }
    }
    static ShapePath Rim(double size,Brush stroke)=>new(){
        Data=Squircle(size,.5),Stroke=stroke,StrokeThickness=1,IsHitTestVisible=false,StrokeLineJoin=PenLineJoin.Round};

    static void BuildFallback(Grid host,double size)
    {
        host.Children.Clear();
        host.Children.Add(new ShapePath{Data=Squircle(size,0),Fill=FallbackPlate,IsHitTestVisible=false});
        var doc=new Canvas{Width=24,Height=24};
        doc.Children.Add(new ShapePath{Data=DocBodyGeo,Fill=DocBody});
        doc.Children.Add(new ShapePath{Data=DocFoldGeo,Fill=DocFold});
        doc.Children.Add(new ShapePath{Data=DocLinesGeo,Stroke=DocLine,StrokeThickness=1.5,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        host.Children.Add(new Viewbox{Width=size*.66,Height=size*.66,Stretch=Stretch.Uniform,Child=doc,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false});
        host.Children.Add(Rim(size,RimLight));
    }
    public static Grid ShellHost(double size)
    {
        var host=new Grid{Width=size,Height=size};
        host.Clip=Squircle(size,0);
        BuildFallback(host,size);
        return host;
    }
    static Image Picture(BitmapSource bmp,double scale)
    {
        var image=new Image{Source=bmp,Width=bmp.PixelWidth*scale,Height=bmp.PixelHeight*scale,Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        return image;
    }
    static Canvas Layer(Image image,double left,double top,double size)
    {
        Canvas.SetLeft(image,left);Canvas.SetTop(image,top);
        var layer=new Canvas{Width=size,Height=size,IsHitTestVisible=false};
        layer.Children.Add(image);
        return layer;
    }
    static double Linear(byte v)
    {
        double s=v/255d;
        return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);
    }
    static UIElement[]? BuildLayers(BitmapSource bmp,double size,
        int minX,int minY,int maxX,int maxY,bool fullBleed,Color average,double averageLum)
    {
        int bw=maxX-minX+1,bh=maxY-minY+1;
        double cx=(minX+maxX+1)/2d,cy=(minY+maxY+1)/2d;
        if(fullBleed)
        {
            double scale=size*1.06/Math.Min(bw,bh);
            var image=Picture(bmp,scale);
            return [Layer(image,size/2-cx*scale,size/2-cy*scale,size),Rim(size,RimBleed)];
        }
        bool graphite=averageLum>.235;
        Color top,bottom;Brush rim;
        if(graphite)
        {
            top=IconPaint.Mix(IconPaint.Hex("#363D4C"),average,.14);
            bottom=IconPaint.Mix(IconPaint.Hex("#191D27"),average,.12);
            rim=RimDark;
        }
        else
        {
            top=IconPaint.Mix(global::System.Windows.Media.Colors.White,average,.05);
            bottom=IconPaint.Mix(IconPaint.Hex("#E3E9F2"),average,.10);
            rim=RimLight;
        }
        double content=size*(1-PlatePadding*2);
        double fit=Math.Min(content/Math.Max(bw,bh),2.5);
        var logo=Picture(bmp,fit);
        var plate=IconPaint.Grad(64,(0,top),(.52,IconPaint.Mix(top,bottom,.5)),(1,bottom));
        return [
            new ShapePath{Data=Squircle(size,0),Fill=plate,IsHitTestVisible=false},
            Layer(logo,size/2-cx*fit,size/2-cy*fit,size),
            Rim(size,rim)];
    }
    public static void ApplyShell(Grid host,BitmapSource? bmp,double size)
    {
        if(bmp==null)return;
        UIElement[]? layers=null;
        try
        {
            int w=bmp.PixelWidth,h=bmp.PixelHeight;
            if(w<=0||h<=0)return;
            int stride=w*4;
            var pixels=new byte[stride*h];
            new FormatConvertedBitmap(bmp,PixelFormats.Bgra32,null,0).CopyPixels(pixels,stride,0);
            int minX=w,minY=h,maxX=-1,maxY=-1;
            long opaque=0;
            double lumSum=0,weightSum=0,rSum=0,gSum=0,bSum=0;
            for(int y=0;y<h;y++)
            {
                int row=y*stride;
                for(int x=0;x<w;x++)
                {
                    int i=row+x*4;
                    byte b=pixels[i],g=pixels[i+1],r=pixels[i+2],a=pixels[i+3];
                    if(a<24)continue;
                    if(x<minX)minX=x;if(x>maxX)maxX=x;
                    if(y<minY)minY=y;if(y>maxY)maxY=y;
                    if(a>=200)opaque++;
                    if(a>=96)
                    {
                        double weight=a/255d;
                        lumSum+=(.2126*Linear(r)+.7152*Linear(g)+.0722*Linear(b))*weight;
                        weightSum+=weight;
                        rSum+=r*weight;gSum+=g*weight;bSum+=b*weight;
                    }
                }
            }
            if(maxX<minX||weightSum<=0)return;
            int bw=maxX-minX+1,bh=maxY-minY+1;
            double fill=opaque/(double)(bw*bh);
            double cover=Math.Min(bw/(double)w,bh/(double)h);
            bool fullBleed=cover>=.80 && fill>=.87;
            var average=Color.FromRgb(
                (byte)Math.Clamp(Math.Round(rSum/weightSum),0,255),
                (byte)Math.Clamp(Math.Round(gSum/weightSum),0,255),
                (byte)Math.Clamp(Math.Round(bSum/weightSum),0,255));
            layers=BuildLayers(bmp,size,minX,minY,maxX,maxY,fullBleed,average,lumSum/weightSum);
        }
        catch(Exception){ layers=null; }
        if(layers==null)return;
        host.Children.Clear();
        foreach(var layer in layers) host.Children.Add(layer);
    }
}

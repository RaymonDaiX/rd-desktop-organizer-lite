namespace GridDesk;

// Dimensions in device-independent pixels. The fixed frame includes the header and scroll gutter.
internal static class GridSteps
{
    public const int FrameWidth=30,FrameHeight=70,MinWidth=210,MinHeight=150;
    public static int Column(bool compact)=>compact?180:90;
    public static int Row(bool compact)=>compact?40:80;
    public static int Columns(double w,bool compact)=>Math.Max(compact?1:2,(int)Math.Round((w-FrameWidth)/Column(compact)));
    public static int Rows(double h,bool compact)=>Math.Max(compact?2:1,(int)Math.Round((h-FrameHeight)/Row(compact)));

    static int Snap(double proposed,double current,int step,int trim,int min,int limit,double scale)
    {
        var count=(int)Math.Round((current-trim)/step);
        var center=trim+count*step;
        // Keep a dead band around the handoff to avoid oscillation between two sizes.
        int next=Math.Abs(proposed-center)<step*.60?count:(int)Math.Round((proposed-trim)/step);
        int most=Math.Max(1,(int)Math.Floor((limit/scale-trim)/step));
        var pixels=Math.Max(min,trim+Math.Min(next,most)*step);
        return (int)Math.Round(pixels*scale);
    }
    public static Box Resize(Box proposed,Box current,int edge,double scale,bool compact,bool folded,Box work)
    {
        bool left=edge is 1 or 4 or 7, right=edge is 2 or 5 or 8;
        bool top=edge is 3 or 4 or 5, bottom=edge is 6 or 7 or 8;
        int x=current.L,y=current.T,r=current.R,b=current.B;
        if(left || right)
        {
            int width=Snap((proposed.R-proposed.L)/scale,(r-x)/scale,Column(compact),FrameWidth,MinWidth,
                left?r-work.L:work.R-x,scale);
            if(left)x=r-width;else r=x+width;
        }
        if(!folded && (top || bottom))
        {
            int height=Snap((proposed.B-proposed.T)/scale,(b-y)/scale,Row(compact),FrameHeight,MinHeight,
                top?b-work.T:work.B-y,scale);
            if(top)y=b-height;else b=y+height;
        }
        return new(x,y,r,b);
    }
}

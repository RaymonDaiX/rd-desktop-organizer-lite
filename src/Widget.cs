using System.Windows.Shell;
namespace GridDesk;

internal sealed class Widget:Window
{
    readonly App app;
    internal readonly WindowEffects Effects;
    public Section Section {get;}
    internal bool PeekExpanded;
    bool peekApplied,peekHeightApplied;
    internal bool NeedsPeek => !Section.Folded && FullHeight()>Section.H;
    readonly DispatcherTimer debounce=new(){Interval=TimeSpan.FromMilliseconds(300)};
    bool closing;
    public Widget(App app,Section g,int index)
    {
        Style=(Style)Application.Current.FindResource(typeof(Window));
        this.app=app;Section=g;Title="RD-Grid · "+g.Name;
        WindowStyle=WindowStyle.None;ShowInTaskbar=false;AllowsTransparency=true;Background=Brushes.Transparent;
        Effects=new WindowEffects(this);
        SourceInitialized+=(_,_)=>{WindowEffects.HideFromSwitcher(this);Effects.Attach();};
        WindowStartupLocation=WindowStartupLocation.Manual;ResizeMode=ResizeMode.CanResize;MinWidth=GridSteps.MinWidth;
        var screen=SystemParameters.WorkArea;
        double width=Math.Min(390,(screen.Width-64)/3-16),height=Math.Min(310,(screen.Height-64)/2-16);
        var x=g.X??(screen.Right-30-(3-index%3)*(width+16)+index/6*28);
        var y=g.Y??(screen.Top+38+(index/3%2)*(height+16)+index/6*34);
        if(g.X==null){g.W=width;g.H=height;}
        if(x<SystemParameters.VirtualScreenLeft-5 || x+120>SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth ||
            y<SystemParameters.VirtualScreenTop-5 || y+50>SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight)
            {x=screen.Left+40+index*24;y=screen.Top+40+index*24;}
        Left=x;Top=y;Width=Math.Clamp(g.W,MinWidth,Math.Max(screen.Width,MinWidth));g.H=Math.Clamp(g.H,GridSteps.MinHeight,Math.Max(screen.Height,GridSteps.MinHeight));
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(10),UseAeroCaptionButtons=false});
        Render();
        debounce.Tick+=(_,_)=>{debounce.Stop();app.Save();};
        Loaded+=(_,_)=>{WindowEffects.HideFromSwitcher(this);Record();};
        MouseEnter+=(_,_)=>app.HoverEnter(this);
        MouseLeave+=(_,_)=>app.HoverLeave(this);
        LocationChanged+=(_,_)=>Record();
        SizeChanged+=(_,_)=>{Record();Effects.Clip(app.CurrentAppearance.Radius);};
        Closing+=(_,e)=>{if(!closing){e.Cancel=true;Dispatcher.BeginInvoke(new Action(app.ShowBoard));}};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape) app.ShowBoard();
            if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control) app.Undo();
        };
    }
    double FullHeight()
    {
        int count=System.Linq.Enumerable.Count(Section.Paths);
        int cols=Math.Max(1,GridSteps.Columns(Width,app.State.Compact));
        return GridSteps.FrameHeight+Math.Ceiling(count/(double)cols)*GridSteps.Row(app.State.Compact);
    }
    double PreviewHeight()
    {
        double bottom=SystemParameters.WorkArea.Bottom;
        var hwnd=new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if(hwnd!=IntPtr.Zero)
        {
            var wa=System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
            var src=PresentationSource.FromVisual(this);
            if(src?.CompositionTarget!=null) bottom=src.CompositionTarget.TransformFromDevice.Transform(new Point(0,wa.Bottom)).Y;
        }
        double wanted=Math.Max(Section.H,FullHeight());
        return Math.Max(Section.H,Math.Min(wanted,bottom-Top));
    }
    void Record()
    {
        if(!IsLoaded || WindowState!=WindowState.Normal || closing || ActualWidth<MinWidth)return;
        Section.X=Left;Section.Y=Top;Section.W=ActualWidth;
        if(!Section.Folded && !PeekExpanded && !peekHeightApplied && ActualHeight>=GridSteps.MinHeight-1) Section.H=ActualHeight;
        debounce.Stop();debounce.Start();
    }
    internal void CommitPhysicalPosition(int physicalX,int physicalY)
    {
        var source=PresentationSource.FromVisual(this);
        var point=source?.CompositionTarget is { } target
            ? target.TransformFromDevice.Transform(new Point(physicalX,physicalY))
            : new Point(physicalX,physicalY);
        double x=point.X,y=point.Y;
        if(Math.Abs(Left-x)>0.01 || Math.Abs(Top-y)>0.01)
        {
            Left=x;Top=y;
        }
        Section.X=Left;Section.Y=Top;
        if(IsLoaded && WindowState==WindowState.Normal && !closing && ActualWidth>=MinWidth)
        {
            debounce.Stop();debounce.Start();
        }
    }
    public void Render()
    {
        var g=Section;
        if(g.Folded)PeekExpanded=false;
        if(!g.Folded && peekApplied!=PeekExpanded && Content is Card)
        {
            peekApplied=PeekExpanded;
            peekHeightApplied=PeekExpanded;
            Height=PeekExpanded?PreviewHeight():g.H;
            if(!PeekExpanded)Dispatcher.BeginInvoke(new Action(()=>peekHeightApplied=false));
            return;
        }
        bool folded=g.Folded;
        double desiredHeight=PeekExpanded?PreviewHeight():g.H;
        Title="RD-Grid · "+g.Name;
        MinHeight=folded?58:GridSteps.MinHeight;MaxHeight=folded?58:double.PositiveInfinity;
        peekHeightApplied=PeekExpanded;
        Height=folded?58:desiredHeight;
        var offset=(Content as Card)?.Scroll.VerticalOffset??0;
        var card=new Card(app,this,g,g.Paths,false){VerticalAlignment=VerticalAlignment.Stretch};
        Content=card;
        peekApplied=PeekExpanded;
        if(IsLoaded)Effects.Restyle(app.CurrentAppearance);
        if(offset>0)card.Scroll.ScrollToVerticalOffset(offset);
    }
    public void Dismiss(){closing=true;debounce.Stop();Close();}
}



namespace GridDesk;

internal sealed class WindowEffects(Widget window)
{
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out Box box);
    [DllImport("user32.dll")] static extern nint MonitorFromRect(in Box box,int flags);
    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo {public int Size;public Box Bounds,Work;public uint Flags;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(nint monitor,ref MonitorInfo info);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] static extern short GetKeyState(int key);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd,int attribute,ref int value,int size);
    GlassLayer? layer;
    const int WM_SIZING=0x214, WM_MOVING=0x216, WM_DWMCOMPOSITIONCHANGED=0x31E;
    public bool Glass { get;private set; }
    (string Material,Color Tint,bool Dark)? last;
    int lastRadius=-1;
    public void Attach()
    {
        var source=(HwndSource)PresentationSource.FromVisual(window)!;
        source.AddHook(Hook);
        window.Closed+=(_,_)=>{layer?.Dispose();layer=null;};

        Apply(source.Handle);
    }
    [DllImport("gdi32.dll")]static extern nint CreateRoundRectRgn(int l,int t,int r,int b,int width,int height);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint obj);
    [DllImport("user32.dll")]static extern int SetWindowRgn(nint hwnd,nint region,bool redraw);
    public void Restyle(Appearance look)
    {
        var h=new WindowInteropHelper(window).Handle;
        if(h==0)return;
        if(last!=(look.Material,Skin.Tint(look),Skin.IsDark))Apply(h,look);
        else if(lastRadius!=look.Radius)Clip(look.Radius);
    }
    public void Clip(int radius)
    {
        var h=new WindowInteropHelper(window).Handle;
        if(h==0 || !GetWindowRect(h,out var bounds))return;
        lastRadius=radius;
        int d=(int)Math.Round(radius*2*GetDpiForWindow(h)/96d);
        var region=CreateRoundRectRgn(0,0,bounds.R-bounds.L+1,bounds.B-bounds.T+1,d,d);
        layer?.Size(bounds.R-bounds.L,bounds.B-bounds.T,d*.5f);
        if(region!=0 && SetWindowRgn(h,region,false)==0)DeleteObject(region);
    }
    void Apply(nint hwnd,Appearance? settings=null)
    {
        int Set(int key,int val)=>DwmSetWindowAttribute(hwnd,key,ref val,4);
        var look=settings??((App)Application.Current).CurrentAppearance;
        Set(33,1);
        Set(20,Skin.IsDark?1:0);
        last=(look.Material,Skin.Tint(look),Skin.IsDark);
        if(layer==null && look.Frost)
        {
            try {layer=new GlassLayer(hwnd);}
            catch(Exception e) {System.Diagnostics.Debug.WriteLine(e);
#if DEBUG
                File.AppendAllText("glass-test.log",e.ToString());
#endif
            }
        }
        Glass=look.Frost && layer!=null;
        layer?.Show(Glass);
        window.Background=Brushes.Transparent;
        Clip(look.Radius);
    }
    IEnumerable<Box> Neighbors()
    {
        foreach(Widget w in Application.Current.Windows.OfType<Widget>())
        {
            if(w==window || !w.IsVisible || w.WindowState!=WindowState.Normal)continue;
            if(GetWindowRect(new WindowInteropHelper(w).Handle,out var b))yield return b;
        }
    }
    nint Hook(nint hwnd,int message,nint wParam,nint lParam,ref bool handled)
    {
        if(message==0x47 || message==0x06)layer?.Sync(); // WINDOWPOSCHANGED / ACTIVATE
        if(message==WM_DWMCOMPOSITIONCHANGED) Apply(hwnd);
        if(lParam==0 || (message!=WM_SIZING && message!=WM_MOVING))return 0;
        if(message==WM_MOVING && GetKeyState(0x10)<0)return 0;
        var box=Marshal.PtrToStructure<Box>(lParam);
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(!GetMonitorInfo(MonitorFromRect(in box,2),ref info))return 0;
        double scale=GetDpiForWindow(hwnd)/96d;
        Box snapped;
        if(message==WM_SIZING)
        {
            if(!GetWindowRect(hwnd,out var current))return 0;
            snapped=GridSteps.Resize(box,current,(int)wParam,scale,((App)Application.Current).State.Compact,window.Section.Folded,info.Work);
        }
        else snapped=Magnet.Snap(box,info.Work,Neighbors(),(int)Math.Round(16*scale),(int)Math.Round(18*scale));
        Marshal.StructureToPtr(snapped,lParam,false);
        handled=true;
        return 1;
    }
}





using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Threading;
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
    [DllImport("user32.dll")] static extern bool GetCursorPos(out NativePoint point);
    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint {public int X,Y;}
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd,int attribute,ref int value,int size);
    GlassLayer? layer;
    bool glassUnavailable;
    bool sizing;
    static int fallbackLogged,glassSuccessLogged,glassFailLogged;
    const int WM_SIZING=0x214, WM_MOVING=0x216, WM_DWMCOMPOSITIONCHANGED=0x31E, WM_ENTERSIZEMOVE=0x231, WM_EXITSIZEMOVE=0x232;
    const uint SWP_NOSIZE=0x0001, SWP_NOZORDER=0x0004, SWP_NOACTIVATE=0x0010;
    public bool Glass {get;private set; }
    (string Material,Color Tint,bool Dark,bool Black,int Transparency,int Radius,bool GlassBorder)? last;
    int lastRadius=-1;
    bool listening;
    // GetDpiForWindow needs Windows 10 1607+; fall back to 96 DPI when unavailable.
    static uint Dpi(nint hwnd)
    {
        try
        {
            uint dpi=GetDpiForWindow(hwnd);
            return dpi==0?96:dpi;
        }
        catch(EntryPointNotFoundException){return 96;}
    }
    double DpiScale()
    {
        try
        {
            double scale=VisualTreeHelper.GetDpi(window).DpiScaleX;
            return scale>0?scale:1;
        }
        catch(Exception)
        {
            var h=new WindowInteropHelper(window).Handle;
            return h==0?1:Dpi(h)/96d;
        }
    }
    float RadiusPhysical()=>(float)(Math.Max(0,lastRadius)*DpiScale());
    public void Attach()
    {
        var source=(HwndSource)PresentationSource.FromVisual(window)!;
        source.AddHook(Hook);
        if(!listening)
        {
            listening=true;
            window.LocationChanged+=(_,_)=>SyncGlass();
            window.SizeChanged+=(_,_)=>SyncGlass();
            window.DpiChanged+=(_,_)=>SyncGlass();
        }
        window.Closed+=(_,_)=>{ReleaseGlass();};
        Apply(source.Handle);
    }
    void SyncGlass()
    {
        if(layer==null || !OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
        layer.SetRadius(RadiusPhysical());
        layer.Sync();
    }
    [SupportedOSPlatform("windows10.0.22000.0")]
    [MethodImpl(MethodImplOptions.NoInlining)]
    static GlassLayer CreateGlass(nint hwnd)=>new(hwnd);
    void ReleaseGlass()
    {
        if(layer==null)return;
        if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))layer.Dispose();
        layer=null;
    }
    [DllImport("gdi32.dll")]static extern nint CreateRoundRectRgn(int l,int t,int r,int b,int width,int height);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint obj);
    [DllImport("user32.dll")]static extern int SetWindowRgn(nint hwnd,nint region,bool redraw);
    public void Restyle(Appearance look)
    {
        var h=new WindowInteropHelper(window).Handle;
        if(h==0)return;
        var key=(look.Material,Skin.Tint(look),Skin.IsDark,look.Black,look.Transparency,look.Radius,look.GlassBorder);
        if(last!=key)Apply(h,look);
        else if(lastRadius!=look.Radius)Clip(look.Radius);
    }
    public void Clip(int radius)
    {
        lastRadius=Math.Max(0,radius);
        var h=new WindowInteropHelper(window).Handle;
        if(h==0 || !GetWindowRect(h,out var bounds))return;
        // Windows 10: SetWindowRgn conflicts with layered WindowChrome windows and breaks hit-testing/dragging.
        // WPF already paints antialiased rounded corners with AllowsTransparency + Card.CornerRadius.
        if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
        double scale=DpiScale();
        float radiusPhysical=(float)(lastRadius*scale);
        int d=(int)Math.Round(radiusPhysical*2);
        var region=CreateRoundRectRgn(0,0,bounds.R-bounds.L+1,bounds.B-bounds.T+1,d,d);
        if(layer!=null && OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))
        {
            layer.SetRadius(radiusPhysical);
            layer.Resize(bounds.R-bounds.L,bounds.B-bounds.T,radiusPhysical);
            layer.Sync();
        }
        if(region!=0 && SetWindowRgn(h,region,false)==0)DeleteObject(region);
    }
    void Apply(nint hwnd,Appearance? settings=null)
    {
        int Set(int key,int val)=>DwmSetWindowAttribute(hwnd,key,ref val,4);
        var look=settings??((App)Application.Current).CurrentAppearance;
        // DWMWA_WINDOW_CORNER_PREFERENCE (33) only exists on Windows 11.
        if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))
        {
            Set(33,1);
            // DWMWA_BORDER_COLOR (34): suppress the system accent/grey frame; WPF paints the 1px edge.
            int borderNone=unchecked((int)0xFFFFFFFE);
            Set(34,borderNone);
        }
        // DWMWA_USE_IMMERSIVE_DARK_MODE is 20 on Windows 10 20H1+/Windows 11 and 19 on 1809-1909.
        int dark=Skin.IsDark?1:0;
        if(Set(20,dark)!=0 && OperatingSystem.IsWindowsVersionAtLeast(10,0,17763))Set(19,dark);
        last=(look.Material,Skin.Tint(look),Skin.IsDark,look.Black,look.Transparency,look.Radius,look.GlassBorder);
        bool canGlass=OperatingSystem.IsWindowsVersionAtLeast(10,0,22000);
        if(!canGlass)
        {
            glassUnavailable=true;
            if(Interlocked.Exchange(ref fallbackLogged,1)==0)
                AppLog.Info("Windows 10 环境：跳过 GlassLayer，使用 WPF 透明圆角平滑降级");
        }
        if(layer==null && !glassUnavailable && look.Frost && canGlass)
        {
            try
            {
                layer=CreateGlass(hwnd);
                if(Interlocked.Exchange(ref glassSuccessLogged,1)==0)
                    AppLog.Info("Windows 11 GlassLayer 启用成功");
            }
            catch(Exception e)
            {
                glassUnavailable=true;System.Diagnostics.Debug.WriteLine(e);
                if(Interlocked.Exchange(ref glassFailLogged,1)==0)
                    AppLog.Warn("Windows 11 GlassLayer 启用失败，已降级："+e.GetType().Name+": "+e.Message);
#if DEBUG
                try{File.AppendAllText("glass-test.log",e.ToString());}catch{}
#endif
            }
        }
        Glass=look.Frost && layer!=null;
        lastRadius=Math.Max(0,look.Radius);
        if(layer!=null && canGlass)
        {
            // Set the physical radius before the first Show/Sync so the host never paints square corners.
            layer.SetRadius(RadiusPhysical());
            layer.SetStrength(1f);
            layer.Show(Glass);
            layer.Sync();
        }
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
    Box SnapMove(nint hwnd,Box box)
    {
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(!GetMonitorInfo(MonitorFromRect(in box,2),ref info))return box;
        double scale=Dpi(hwnd)/96d;
        return Magnet.Snap(box,info.Work,Neighbors(),(int)Math.Round(16*scale),(int)Math.Round(18*scale));
    }
    static Button? ParentButton(object? origin)
    {
        while(origin!=null)
        {
            if(origin is Button button)return button;
            if(origin is Visual visual)origin=VisualTreeHelper.GetParent(visual);
            else if(origin is System.Windows.FrameworkContentElement content)origin=content.Parent;
            else break;
        }
        return null;
    }
    internal void AttachHeaderDrag(FrameworkElement header)=>AttachHeaderDrag(header,null);
    internal void AttachHeaderDrag(FrameworkElement header,Action? onDoubleClick)
    {
        bool dragging=false,moved=false;
        int lastDx=0,lastDy=0;
        NativePoint startCursor=default;
        Box startRect=default;
        void Finish(bool commit)
        {
            if(!dragging)return;
            dragging=false;
            var hwnd=new WindowInteropHelper(window).Handle;
            if(commit && moved && hwnd!=0 && GetWindowRect(hwnd,out var final))
            {
                try
                {
                    window.CommitPhysicalPosition(final.L,final.T);
                    AppLog.Info($"桌面分格拖动结束：位移 {lastDx}×{lastDy} 物理像素");
                }
                catch(Exception e){AppLog.Error("桌面分格拖动收尾异常",e);}
            }
            try { if(header.IsMouseCaptured)header.ReleaseMouseCapture(); }
            catch(Exception e){AppLog.Error("桌面分格释放鼠标捕获异常",e);}
            try { if(Application.Current is App app)app.HoverRelease(); }
            catch(Exception e){AppLog.Error("桌面分格拖动释放悬停异常",e);}
        }
        header.MouseLeftButtonDown+=(_,e)=>{
            if(ParentButton(e.OriginalSource)!=null)return;
            if(e.ClickCount==2)
            {
                onDoubleClick?.Invoke();
                e.Handled=true;
                return;
            }
            try
            {
                if(e.LeftButton!=MouseButtonState.Pressed)return;
                var hwnd=new WindowInteropHelper(window).Handle;
                if(hwnd==0 || !GetWindowRect(hwnd,out var rect) || !GetCursorPos(out var cursor))return;
                if(!header.CaptureMouse())return;
                dragging=true;moved=false;lastDx=lastDy=0;startCursor=cursor;startRect=rect;
                if(Application.Current is App app)app.HoverHold();
                e.Handled=true;
            }
            catch(Exception ex)
            {
                AppLog.Error("桌面分格拖动按下异常",ex);
                if(dragging)Finish(false);
            }
        };
        header.MouseMove+=(_,e)=>{
            if(!dragging)return;
            try
            {
                if(e.LeftButton!=MouseButtonState.Pressed){Finish(true);return;}
                if(!GetCursorPos(out var cursor))return;
                int dx=cursor.X-startCursor.X,dy=cursor.Y-startCursor.Y;
                if(dx==0 && dy==0)return;
                var hwnd=new WindowInteropHelper(window).Handle;
                if(hwnd==0)return;
                var proposed=DragBox.Move(startRect,dx,dy);
                bool snap=GetKeyState(0x10)>=0;
                var target=snap?SnapMove(hwnd,proposed):proposed;
                SetWindowPos(hwnd,0,target.L,target.T,0,0,SWP_NOSIZE|SWP_NOZORDER|SWP_NOACTIVATE);
                if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))SyncGlass();
                moved=true;lastDx=dx;lastDy=dy;
                e.Handled=true;
            }
            catch(Exception ex)
            {
                AppLog.Error("桌面分格拖动移动异常",ex);
                Finish(false);
            }
        };
        header.MouseLeftButtonUp+=(_,e)=>{
            if(!dragging)return;
            Finish(true);
            e.Handled=true;
        };
        header.LostMouseCapture+=(_,_)=>{if(dragging)Finish(true);};
    }
    nint Hook(nint hwnd,int message,nint wParam,nint lParam,ref bool handled)
    {
        if(message==0x47 || message==0x06)SyncGlass(); // WINDOWPOSCHANGED / ACTIVATE
        if(message==WM_DWMCOMPOSITIONCHANGED) Apply(hwnd);
        if(message==WM_ENTERSIZEMOVE && Application.Current is App moving) moving.HoverHold();
        if(message==WM_EXITSIZEMOVE)
        {
            if(Application.Current is App moved) moved.HoverRelease();
            if(sizing)
            {
                sizing=false;
                if(GetWindowRect(hwnd,out var final))
                    AppLog.Info($"边缘缩放结束：{final.R-final.L}×{final.B-final.T} 物理像素");
            }
        }
        if(lParam==0 || (message!=WM_SIZING && message!=WM_MOVING))return 0;
        if(message==WM_SIZING) sizing=true;
        if(message==WM_MOVING && GetKeyState(0x10)<0)return 0;
        var box=Marshal.PtrToStructure<Box>(lParam);
        Box snapped;
        if(message==WM_SIZING)
        {
            var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
            if(!GetMonitorInfo(MonitorFromRect(in box,2),ref info))return 0;
            double scale=Dpi(hwnd)/96d;
            if(!GetWindowRect(hwnd,out var current))return 0;
            snapped=GridSteps.Resize(box,current,(int)wParam,scale,((App)Application.Current).State.Compact,window.Section.Folded,info.Work);
        }
        else snapped=SnapMove(hwnd,box);
        Marshal.StructureToPtr(snapped,lParam,false);
        handled=true;
        return 1;
    }
    const int GWL_EXSTYLE=-20;
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW",SetLastError=true)]
    static extern nint GetWindowLongPtr(nint hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW",SetLastError=true)]
    static extern nint SetWindowLongPtr(nint hwnd,int index,nint value);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int width,int height,uint flags);
    // Keep desktop widgets and loose icons out of Alt+Tab, Task View and the taskbar.
    // Only the HWND owned by the supplied WPF window is touched; failures are non-fatal.
    internal static void HideFromSwitcher(Window window)
    {
        try
        {
            var hwnd=new WindowInteropHelper(window).Handle;
            if(hwnd==0)return;
            nint toolWindow=(nint)0x00000080, appWindow=(nint)0x00040000;
            nint style=GetWindowLongPtr(hwnd,GWL_EXSTYLE);
            nint updated=(style|toolWindow)&~appWindow;
            if(updated==style)return;
            SetWindowLongPtr(hwnd,GWL_EXSTYLE,updated);
            // SWP_NOSIZE|SWP_NOMOVE|SWP_NOZORDER|SWP_NOACTIVATE|SWP_FRAMECHANGED
            SetWindowPos(hwnd,0,0,0,0,0,0x0001|0x0002|0x0004|0x0010|0x0020);
        }
        catch(Exception e)
        {
            System.Diagnostics.Debug.WriteLine(e);
        }
    }
}

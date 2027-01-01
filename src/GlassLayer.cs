using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using System.Numerics;
using System.Runtime.Versioning;
using WinRT;
namespace GridDesk;

// A bottom visual blurs what's behind the HWND. Its own geometric clip prevents
// the compositor from drawing a rectangle outside the WPF panel's rounded edge.
// Requires Windows 11: DWMWA_USE_HOSTBACKDROPBRUSH (17) and the WinRT composition host backdrop.
[SupportedOSPlatform("windows10.0.22000.0")]
internal sealed class GlassLayer:IDisposable
{
    [ComImport,Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopInterop
    {
        void CreateDesktopWindowTarget(nint hwnd,[MarshalAs(UnmanagedType.Bool)] bool top,out nint target);
        void EnsureOnThread(uint id);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct QueueOptions { public int Size,Thread,Apartment; }
    [DllImport("CoreMessaging.dll")]
    static extern int CreateDispatcherQueueController(QueueOptions options,out nint controller);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern nint CreateWindowEx(uint ex,string cls,string title,uint style,int x,int y,int w,int h,nint parent,nint menu,nint module,nint param);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out Box rect);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd,int attr,ref int value,int size);
    readonly nint panel,host;
    bool enabled,visible,moving,disposed;
    float radius;
    static nint queue;
    static Compositor? compositor;
    readonly DesktopWindowTarget target;
    readonly SpriteVisual visual;
    readonly CompositionRoundedRectangleGeometry geometry;
    readonly CompositionGeometricClip clip;
    readonly CompositionBackdropBrush brush;
    internal GlassLayer(nint hwnd)
    {
        if(queue==0 && Windows.System.DispatcherQueue.GetForCurrentThread()==null)
            Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new QueueOptions{Size=12,Thread=2,Apartment=2},out queue));
        var c=compositor??=new Compositor();
        panel=hwnd;
        // WS_EX_NOACTIVATE | NOREDIRECTIONBITMAP | TOOLWINDOW | TRANSPARENT
        host=CreateWindowEx(0x082000A0,"Static","",0x80000000,0,0,0,0,0,0,0,0);
        if(host==0)throw new System.ComponentModel.Win32Exception();
        try
        {
        int enable=1;
        Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(host,17,ref enable,4));
        c.As<IDesktopInterop>().CreateDesktopWindowTarget(host,false,out var raw);
        try {target=MarshalInspectable<DesktopWindowTarget>.FromAbi(raw);}
        finally {Marshal.Release(raw);}
        visual=c.CreateSpriteVisual();
        geometry=c.CreateRoundedRectangleGeometry();
        clip=c.CreateGeometricClip(geometry);
        visual.Clip=clip;
        brush=c.CreateHostBackdropBrush();
        visual.Brush=brush;
        target.Root=visual;
        }
        catch{DestroyWindow(host);throw;}
    }
    public void SetRadius(float radiusPhysical)=>radius=Math.Max(0f,radiusPhysical);
    public void Resize(int widthPhysical,int heightPhysical,float radiusPhysical)
    {
        if(widthPhysical<=0 || heightPhysical<=0)return;
        var size=new Vector2(widthPhysical,heightPhysical);
        visual.Size=geometry.Size=size;
        geometry.CornerRadius=new Vector2(Math.Min(radiusPhysical,Math.Min(widthPhysical,heightPhysical)*.5f));
    }
    public void SetStrength(float value)=>visual.Opacity=Math.Clamp(value,0f,1f);
    public void Show(bool value){enabled=value;Sync();}
    public void Sync()
    {
        if(disposed || moving)return;
        moving=true;
        try
        {
            bool show=enabled && IsWindowVisible(panel) && !IsIconic(panel);
            if(show && GetWindowRect(panel,out var box) && box.R>box.L && box.B>box.T)
            {
                // Re-measure the WPF panel on every sync so the host geometry and radius never drift.
                int w=box.R-box.L,h=box.B-box.T;
                Resize(w,h,radius);
                SetWindowPos(host,panel,box.L,box.T,w,h,0x10|0x200|0x40);
                visible=true;
            }
            else if(visible)
            {
                SetWindowPos(host,0,0,0,0,0,0x97);
                visible=false;
            }
        }
        finally{moving=false;}
    }
    public void Dispose()
    {
        if(disposed)return;
        enabled=false;
        try{Sync();}catch{}
        disposed=true;
        if(host!=0)DestroyWindow(host);
        try
        {
            target.Root=null;
            visual.Dispose();clip.Dispose();geometry.Dispose();brush.Dispose();target.Dispose();
        }
        catch
        {
            // Releasing COM objects during shutdown must not fail process exit.
        }
    }
}

using System;
using System.Runtime.InteropServices;
using System.IO;

namespace GridDesk;

// Only the Explorer desktop list. Never change the user's permanent Explorer setting.
public sealed class DesktopIcons
{
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string className,string? name);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle,int index);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr handle,int command);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();

    readonly string marker;
    public DesktopIcons(string folder) { marker=Path.Combine(folder,"hidden-desktop.txt"); }
    public static IntPtr Find()
    {
        GetWindowThreadProcessId(GetShellWindow(),out uint shell);
        if(shell==0) return IntPtr.Zero;
        foreach(string type in new[]{"Progman","WorkerW"})
        {
            IntPtr host=IntPtr.Zero;
            while((host=FindWindowEx(IntPtr.Zero,host,type,null))!=IntPtr.Zero)
            {
                var view=FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null);
                if(view==IntPtr.Zero) continue;
                var list=FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
                if(list==IntPtr.Zero)continue;
                GetWindowThreadProcessId(list,out uint owner);
                if(owner==shell)return list;
            }
        }
        return IntPtr.Zero;
    }
    public static bool Visible(IntPtr handle)=>(GetWindowLong(handle,-16)&0x10000000)!=0;
    static string Identity(IntPtr list)
    {
        GetWindowThreadProcessId(list,out uint pid);
        return pid+"-"+list.ToInt64();
    }
    public bool Hide()
    {
        var list=Find();
        if(list==IntPtr.Zero)return false;
        if(!Visible(list))return true;
        // Remember only a list that was visible before this app hid it.
        File.WriteAllText(marker,Identity(list));
        return ShowWindowAsync(list,0);
    }
    public void Restore()
    {
        if(!File.Exists(marker))return;
        var list=Find();
        if(list==IntPtr.Zero)return;
        if(File.ReadAllText(marker)==Identity(list) && !ShowWindowAsync(list,8))return;
        File.Delete(marker);
    }
}

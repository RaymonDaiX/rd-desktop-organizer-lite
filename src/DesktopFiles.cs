using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GridDesk;

public static class DesktopFiles
{
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateDirectory(string name,IntPtr security);
    static string Destination(string root,string name)
    {
        name=name.Trim();
        if(name.Length==0 || name.EndsWith('.') || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
            SortRules.IsIgnored(name) || System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|AUX|PRN|NUL|COM\d|LPT\d)(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            throw new ArgumentException("请使用有效的文件夹名称。");
        string path=Path.Combine(root,name);
        if(Path.Exists(path))throw new IOException("同名文件或文件夹已存在，请换个名称。");
        return path;
    }
    public static string Create(string root,string name)
    {
        var path=Destination(root,name);
        if(!CreateDirectory(path,0))throw new Win32Exception(Marshal.GetLastWin32Error());
        return path;
    }
    public static string Rename(string path,string name)
    {
        var next=Destination(Path.GetDirectoryName(path)!,name);
        if(Directory.Exists(path))Directory.Move(path,next);else File.Move(path,next);
        return next;
    }

    [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation
    {
        void Advise();void Unadvise();void SetOperationFlags(uint flags);
        void SetProgressMessage();void SetProgressDialog();void SetProperties();void SetOwnerWindow(nint hwnd);
        void ApplyPropertiesToItem();void ApplyPropertiesToItems();void RenameItem();void RenameItems();
        void MoveItem();void MoveItems();void CopyItem();void CopyItems();
        void DeleteItem(nint item,[MarshalAs(UnmanagedType.Interface)] IGuard guard);
        void DeleteItems();void NewItem();void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
    }
    [ComVisible(true),Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGuard
    {
        void StartOperations();void FinishOperations(int hr);
        void PreRenameItem(uint f,nint a,nint b);void PostRenameItem(uint f,nint a,nint b,int hr,nint c);
        void PreMoveItem(uint f,nint a,nint b,nint c);void PostMoveItem(uint f,nint a,nint b,nint c,int hr,nint d);
        void PreCopyItem(uint f,nint a,nint b,nint c);void PostCopyItem(uint f,nint a,nint b,nint c,int hr,nint d);
        [PreserveSig]int PreDeleteItem(uint flags,nint item);
        void PostDeleteItem(uint flags,nint item,int hr,nint result);
        void PreNewItem(uint f,nint a,nint b);void PostNewItem(uint f,nint a,nint b,nint c,uint attr,int hr,nint d);
        void UpdateProgress(uint total,uint done);void ResetTimer();void PauseTimer();void ResumeTimer();
    }
    [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
    public sealed class Guard:IGuard
    {
        public void StartOperations(){} public void FinishOperations(int hr){}
        public void PreRenameItem(uint f,nint a,nint b){} public void PostRenameItem(uint f,nint a,nint b,int hr,nint c){}
        public void PreMoveItem(uint f,nint a,nint b,nint c){} public void PostMoveItem(uint f,nint a,nint b,nint c,int hr,nint d){}
        public void PreCopyItem(uint f,nint a,nint b,nint c){} public void PostCopyItem(uint f,nint a,nint b,nint c,int hr,nint d){}
        // Cancel permanently destructive fallback when the Shell cannot recycle.
        public int PreDeleteItem(uint flags,nint item)=>(flags&0x80)!=0?0:unchecked((int)0x80004004);
        public void PostDeleteItem(uint flags,nint item,int hr,nint result){}
        public void PreNewItem(uint f,nint a,nint b){} public void PostNewItem(uint f,nint a,nint b,nint c,uint attr,int hr,nint d){}
        public void UpdateProgress(uint total,uint done){} public void ResetTimer(){} public void PauseTimer(){} public void ResumeTimer(){}
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,nint context,in Guid iid,out nint item);
    public static bool Recycle(string path,nint hwnd)
    {
        string full=Path.GetFullPath(path);
        string root=Path.GetPathRoot(full)!;
        if(full.StartsWith(@"\\") || new DriveInfo(root).DriveType!=DriveType.Fixed || Layout.Same.Equals(full,root)
            || Layout.Roots.Any(d=>Layout.Same.Equals(full,d)))throw new IOException("此位置不支持安全回收。");
        var op=(IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"),true)!)!;
        nint item=0;
        try
        {
            SHCreateItemFromParsingName(full,0,new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),out item);
            op.SetOwnerWindow(hwnd);
            op.SetOperationFlags(0x80000|0x40|0x4|0x10|0x400); // recycle + undo, confirmation owned by app
            op.DeleteItem(item,new Guard());
            op.PerformOperations();
            op.GetAnyOperationsAborted(out var aborted);
            return !aborted && !Path.Exists(full);
        }
        finally {if(item!=0)Marshal.Release(item);Marshal.FinalReleaseComObject(op);}
    }
}

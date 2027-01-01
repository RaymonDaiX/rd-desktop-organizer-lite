using System;
using System.Runtime.InteropServices;
using System.Text;

namespace GridDesk;

// Distinguishes the real Explorer desktop surface from external windows and our own windows.
internal static class DesktopDrop
{
    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll", EntryPoint = "GetCursorPos")]
    static extern bool NativeGetCursorPos(out NativePoint point);
    [DllImport("user32.dll", EntryPoint = "WindowFromPoint")]
    static extern IntPtr NativeWindowFromPoint(NativePoint point);
    [DllImport("user32.dll", EntryPoint = "GetAncestor")]
    static extern IntPtr NativeGetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    static extern int NativeGetClassName(IntPtr hwnd, StringBuilder buffer, int maxCount);

    const uint GaRoot = 2;

    public static bool IsDesktopClass(string? name) => name is "Progman" or "WorkerW";

    public static bool IsBlankDesktopAtCursor(IntPtr sourceHwnd = default) =>
        TryBlankDesktopAtCursor(sourceHwnd, out _, out _);

    public static bool TryBlankDesktopAtCursor(IntPtr sourceHwnd, out int screenX, out int screenY)
    {
        screenX = 0;
        screenY = 0;
        if (!NativeGetCursorPos(out var point)) return false;
        screenX = point.X;
        screenY = point.Y;
        IntPtr hit = NativeWindowFromPoint(point);
        if (hit == IntPtr.Zero) return false;
        IntPtr root = NativeGetAncestor(hit, GaRoot);
        if (root == IntPtr.Zero) root = hit;
        if (sourceHwnd != IntPtr.Zero && (hit == sourceHwnd || root == sourceHwnd)) return false;
        var buffer = new StringBuilder(64);
        int length = NativeGetClassName(root, buffer, buffer.Capacity);
        return length > 0 && IsDesktopClass(buffer.ToString(0, length));
    }
}

using System;
using System.IO;

namespace GridDesk;

internal static class DesktopDragFormats
{
    public const string Loose = "GridDesk.LoosePath";
    public const string Item = "GridDesk.Item.1";
    public const string Section = "GridDesk.Section.1";
    public const string PreferredDropEffect = "Preferred DropEffect";
    public const int EffectCopy = 1;
    public const int EffectMove = 2;
    public const int EffectLink = 4;
}

internal static class DragPayload
{
    // Returns the real absolute path exposed through CF_HDROP / FileDrop. Relative or missing paths are omitted.
    public static string[]? SingleAbsoluteFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            if (!Path.IsPathFullyQualified(path)) return null;
            string full = Path.GetFullPath(path);
            if (!File.Exists(full) && !Directory.Exists(full)) return null;
            return new[] { full };
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return null;
        }
    }

    // CFSTR_PREFERREDDROPEFFECT is a little-endian DWORD; only DROPEFFECT_COPY is ever published.
    public static byte[] PreferredDropEffectBytes() => BitConverter.GetBytes(DesktopDragFormats.EffectCopy);
}

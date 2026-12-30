using System;

namespace GridDesk;

internal static class SortRules
{
    private static readonly System.Collections.Generic.HashSet<string> MetadataNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "desktop.ini", "thumbs.db", "ehthumbs.db", "ehthumbs_vista.db"
    };

    public static bool IsIgnored(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        var name = System.IO.Path.GetFileName(path);
        if (string.IsNullOrEmpty(name)) return false;

        if (MetadataNames.Contains(name)) return true;
        if (name.StartsWith("~$", StringComparison.Ordinal)) return true;

        // Word 等 Office 临时文件，如 ~WRL0001.tmp
        return name.StartsWith("~", StringComparison.Ordinal) &&
               name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);
    }
}

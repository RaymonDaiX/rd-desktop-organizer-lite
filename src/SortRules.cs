using System;
using System.Collections.Generic;
using System.IO;

namespace GridDesk;

internal static class SortRules
{
    private static readonly HashSet<string> AppExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle",
        ".lnk", ".url", ".appref-ms",
        ".bat", ".cmd", ".com", ".ps1", ".vbs", ".wsf"
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".doc", ".docx", ".dot", ".dotx", ".rtf",
        ".xls", ".xlsx", ".xlsm", ".xlsb", ".csv",
        ".ppt", ".pptx", ".pps", ".ppsx",
        ".pdf", ".txt", ".md", ".ofd", ".xps",
        ".odt", ".ods", ".odp", ".wps", ".et", ".dps",
        ".epub", ".mobi", ".azw3", ".html", ".htm",
        ".one", ".pub", ".vsd", ".vsdx"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".jfif", ".png", ".gif", ".bmp", ".webp",
        ".tif", ".tiff", ".svg", ".ico", ".heic", ".avif",
        ".cr2", ".nef", ".arw", ".dng",
        // 设计师文件
        ".psd", ".psb", ".ai", ".eps", ".indd", ".idml",
        ".sketch", ".fig", ".xd", ".cdr", ".afdesign", ".afphoto", ".afpub"
    };

    private static readonly HashSet<string> MediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav", ".flac", ".aac", ".ogg", ".oga", ".opus", ".m4a",
        ".wma", ".aiff", ".ape", ".mid", ".midi",
        ".mp4", ".m4v", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm",
        ".mpg", ".mpeg", ".ts", ".mts", ".m2ts", ".3gp", ".vob", ".rm", ".rmvb",
        // 视频工程
        ".prproj", ".aep", ".aepx", ".veg", ".vf", ".drp", ".camproj",
        ".kdenlive", ".mlt", ".fcpxml", ".wlmp", ".wfp"
    };

    private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".tbz2",
        ".xz", ".txz", ".zst", ".cab", ".iso"
    };

    private static readonly HashSet<string> MetadataNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "desktop.ini", "thumbs.db", "ehthumbs.db", "ehthumbs_vista.db"
    };

    public static string Category(string path, bool isDirectory)
    {
        if (isDirectory) return "文件夹";
        if (string.IsNullOrWhiteSpace(path)) return "其他";

        var extension = Path.GetExtension(path);
        if (string.IsNullOrEmpty(extension)) return "其他";

        if (AppExtensions.Contains(extension)) return "应用";
        if (ImageExtensions.Contains(extension)) return "图片";
        if (MediaExtensions.Contains(extension)) return "影音";
        if (DocumentExtensions.Contains(extension)) return "文档";
        if (ArchiveExtensions.Contains(extension)) return "压缩包";
        return "其他";
    }

    public static bool IsIgnored(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        var name = Path.GetFileName(path);
        if (string.IsNullOrEmpty(name)) return false;

        if (MetadataNames.Contains(name)) return true;
        if (name.StartsWith("~$", StringComparison.Ordinal)) return true;

        // Word 等 Office 临时文件，如 ~WRL0001.tmp
        return name.StartsWith("~", StringComparison.Ordinal) &&
               name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);
    }
}

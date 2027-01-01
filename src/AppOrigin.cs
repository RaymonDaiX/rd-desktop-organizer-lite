#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace GridDesk;

internal enum AppOrigin { Windows, ThirdParty, Other }

internal static class AppOriginResolver
{
    private static readonly HashSet<string> AppExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".exe", ".com", ".bat", ".cmd", ".msi", ".scr", ".cpl", ".msc" };

    private static readonly HashSet<string> SystemShellPages = new(StringComparer.OrdinalIgnoreCase)
    {
        "shell:MyComputerFolder", "shell:RecycleBinFolder", "shell:ControlPanelFolder",
        "shell:PrintersFolder", "shell:Fonts", "shell:NetworkPlacesFolder", "shell:UserProfiles",
        "shell:CommonPrograms", "shell:Startup", "shell:CommonStartup", "shell:Libraries",
        "shell:PublicLibrariesFolder", "shell:ConnectionsFolder"
    };

    // 预装 Appx 包名（包家族或 WindowsApps 文件夹名，去掉 "_" 及之后部分），不依据显示名判断。
    private static readonly HashSet<string> InboxPackages = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft.WindowsCalculator", "Microsoft.Windows.Photos", "Microsoft.WindowsNotepad",
        "Microsoft.Paint", "Microsoft.WindowsTerminal", "Microsoft.WindowsStore",
        "Microsoft.ScreenSketch", "Microsoft.WindowsAlarms", "Microsoft.WindowsCamera",
        "Microsoft.WindowsSoundRecorder", "Microsoft.ZuneMusic", "Microsoft.ZuneVideo",
        "Microsoft.BingWeather", "Microsoft.WindowsMaps", "Microsoft.People",
        "Microsoft.windowscommunicationsapps", "Microsoft.MicrosoftStickyNotes",
        "Microsoft.WindowsFeedbackHub", "Microsoft.GetHelp", "Microsoft.Getstarted",
        "Microsoft.MicrosoftSolitaireCollection", "Microsoft.XboxApp", "Microsoft.GamingApp",
        "Microsoft.YourPhone", "Microsoft.Microsoft3DViewer", "Microsoft.Print3D",
        "Microsoft.SkypeApp", "Microsoft.OutlookForWindows", "Microsoft.DesktopAppInstaller",
        "Microsoft.549981C3F5F10", "Microsoft.MicrosoftEdge", "Microsoft.MicrosoftEdge.Stable"
    };

    internal static AppOrigin Resolve(string path)
    {
        string raw = Clean(path);
        if (raw.Length == 0) return AppOrigin.Other;
        if (raw.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return Classify(raw);
        if (!string.Equals(Path.GetExtension(raw), ".lnk", StringComparison.OrdinalIgnoreCase))
            return Classify(raw);

        string full = FullPath(raw);
        if (!File.Exists(full)) return AppOrigin.ThirdParty;
        try
        {
            // 只读解析快捷方式（永不 Save、不执行）；WScript 失败时退回 Shell32 FolderItem.GetLink。
            if (TryWScript(full, out string target, out string args) || TryShellLink(full, out target, out args))
            {
                if (!string.IsNullOrWhiteSpace(target)) return Classify(target, args);
            }
        }
        catch
        {
            // 无法解析的 .lnk 按第三方处理。
        }
        return AppOrigin.ThirdParty;
    }

    internal static AppOrigin Classify(string target, string arguments = "")
    {
        target = Clean(target);
        arguments = (arguments ?? "").Trim();
        if (target.Length == 0) return AppOrigin.Other;
        if (target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return ClassifyShell(target);

        string full = FullPath(target);
        string fileName = Path.GetFileName(full);

        // explorer.exe 携带 shell:AppsFolder 时按目标应用包判断，避免把第三方 UWP 误判为 Windows。
        if (fileName.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) && arguments.Length > 0)
        {
            int idx = arguments.IndexOf("shell:AppsFolder", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                int end = idx;
                while (end < arguments.Length && !char.IsWhiteSpace(arguments[end]) && arguments[end] != '"') end++;
                return ClassifyShell(arguments.Substring(idx, end - idx).Trim('"', '\\'));
            }
        }

        string ext = Path.GetExtension(full);
        if (ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase)) return AppOrigin.ThirdParty;
        if (ext.Equals(".url", StringComparison.OrdinalIgnoreCase) ||
            ext.Equals(".appref-ms", StringComparison.OrdinalIgnoreCase)) return AppOrigin.ThirdParty;
        if (!AppExtensions.Contains(ext)) return AppOrigin.Other;

        string win = Root(Environment.GetEnvironmentVariable("WINDIR"), Environment.SpecialFolder.Windows);
        string pf = Root(Environment.GetEnvironmentVariable("ProgramFiles"), Environment.SpecialFolder.ProgramFiles);
        string pf86 = Root(Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.SpecialFolder.ProgramFilesX86);

        foreach (string root in new[] { pf, pf86 })
        {
            if (root.Length == 0) continue;

            string windowsApps = root + "\\WindowsApps";
            if (IsUnder(full, windowsApps))
            {
                string rel = full.Substring(windowsApps.Length + 1);
                int slash = rel.IndexOf('\\');
                string pkg = slash >= 0 ? rel[..slash] : rel;
                return IsInboxPackage(pkg) ? AppOrigin.Windows : AppOrigin.ThirdParty;
            }
            if (IsUnder(full, root + "\\Microsoft\\Edge\\Application")) return AppOrigin.Windows;
            if (IsUnder(full, root + "\\Windows NT") || IsUnder(full, root + "\\Windows Media Player") ||
                IsUnder(full, root + "\\Internet Explorer")) return AppOrigin.Windows;
        }

        if (IsUnder(full, win)) return AppOrigin.Windows;
        return AppOrigin.ThirdParty;
    }

    private static AppOrigin ClassifyShell(string shell)
    {
        const string appsFolder = "shell:AppsFolder";
        string s = shell.Trim().Trim('"', '\\');
        if (s.StartsWith(appsFolder, StringComparison.OrdinalIgnoreCase))
        {
            string rest = s.Substring(appsFolder.Length).Trim('\\', '/', ' ', '"');
            if (rest.Length == 0) return AppOrigin.Windows;
            int bang = rest.IndexOf('!');
            return IsInboxPackage(bang >= 0 ? rest[..bang] : rest) ? AppOrigin.Windows : AppOrigin.ThirdParty;
        }
        return SystemShellPages.Contains(s) ? AppOrigin.Windows : AppOrigin.Other;
    }

    private static bool IsInboxPackage(string package)
    {
        int us = package.IndexOf('_');
        string name = (us >= 0 ? package[..us] : package).Trim();
        return InboxPackages.Contains(name);
    }

    private static bool TryWScript(string lnk, out string target, out string args)
    {
        target = "";
        args = "";
        object? com = null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return false;
            com = Activator.CreateInstance(type);
            if (com == null) return false;
            dynamic shortcut = null!;
            try
            {
                shortcut = ((dynamic)com).CreateShortcut(lnk);
                target = (string?)shortcut.TargetPath ?? "";
                args = (string?)shortcut.Arguments ?? "";
            }
            finally
            {
                Release((object?)shortcut);
            }
            return target.Length > 0;
        }
        catch
        {
            target = "";
            args = "";
            return false;
        }
        finally
        {
            Release(com);
        }
    }

    private static bool TryShellLink(string lnk, out string target, out string args)
    {
        target = "";
        args = "";
        object? shell = null, folder = null, item = null, link = null;
        try
        {
            var type = Type.GetTypeFromProgID("Shell.Application");
            if (type == null) return false;
            shell = Activator.CreateInstance(type);
            if (shell == null) return false;
            string? dir = Path.GetDirectoryName(lnk);
            string name = Path.GetFileName(lnk);
            if (string.IsNullOrEmpty(dir) || name.Length == 0) return false;

            folder = ((dynamic)shell).NameSpace(dir);
            if (folder == null) return false;
            item = ((dynamic)folder).ParseName(name);
            if (item == null) return false;
            link = ((dynamic)item).GetLink;
            if (link == null) return false;

            target = (string?)((dynamic)link).Path ?? "";
            args = (string?)((dynamic)link).Arguments ?? "";
            return target.Length > 0;
        }
        catch
        {
            target = "";
            args = "";
            return false;
        }
        finally
        {
            Release(link);
            Release(item);
            Release(folder);
            Release(shell);
        }
    }

    private static void Release(object? com)
    {
        if (com == null) return;
        try { Marshal.FinalReleaseComObject(com); } catch { }
    }

    private static string Clean(string? value)
    {
        string s = (value ?? "").Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') s = s[1..^1].Trim();
        if (s.Length == 0) return "";
        try { return Environment.ExpandEnvironmentVariables(s); }
        catch { return s; }
    }

    private static string FullPath(string path)
    {
        try { return Path.GetFullPath(path).Replace('/', '\\'); }
        catch { return path.Replace('/', '\\'); }
    }

    private static string Root(string? env, Environment.SpecialFolder folder)
    {
        string v = string.IsNullOrWhiteSpace(env) ? Environment.GetFolderPath(folder) : env!;
        return v.TrimEnd('\\', '/');
    }

    private static bool IsUnder(string path, string root)
    {
        if (string.IsNullOrEmpty(root)) return false;
        root = root.TrimEnd('\\', '/');
        return path.Length > root.Length
            && path.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            && path[root.Length] == '\\';
    }
}

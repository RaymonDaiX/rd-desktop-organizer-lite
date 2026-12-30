using System;

namespace GridDesk
{
    // 将快捷方式显示名归一为简短产品名，例如 “AutoCAD 2026 - 简体中文 (Simplified Chinese)” → “AutoCad”。
    internal static class AppTitles
    {
        private static readonly (string Product, string Display)[] Known =
        {
            ("AutoCAD", "AutoCad"),
            ("3ds Max", "3ds Max"),
            ("3dsMax", "3ds Max"),
            ("SketchUp", "SketchUp"),
            ("LayOut", "LayOut"),
            ("Blender", "Blender"),
        };

        public static string Shorten(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return title ?? string.Empty;

            string name = title.Trim();
            foreach (var (product, display) in Known)
            {
                if (name.Length < product.Length) continue;
                if (!name.StartsWith(product, StringComparison.OrdinalIgnoreCase)) continue;
                if (!IsVersionTail(name.Substring(product.Length))) continue;
                return display;
            }
            return title; // 未知软件原样返回
        }

        // 产品名之后只允许空白、版本数字、括号或连字符版本号，
        // 避免误改同前缀产品：如 AutoCAD LT / AutoCAD Map 3D、BlenderBIM、SketchUp Viewer 等。
        private static bool IsVersionTail(string tail)
        {
            int i = 0;
            while (i < tail.Length && (tail[i] == ' ' || tail[i] == '\t')) i++;
            if (i == tail.Length) return true;

            char c = tail[i];
            if (char.IsDigit(c)) return true;
            if (c == '(' || c == '（' || c == '[') return true;
            if (c == '-' || c == '–' || c == '_')
            {
                int j = i + 1;
                while (j < tail.Length && tail[j] == ' ') j++;
                return j == tail.Length || char.IsDigit(tail[j]);
            }
            if ((c == 'v' || c == 'V') && i + 1 < tail.Length && char.IsDigit(tail[i + 1])) return true;
            return false;
        }
    }
}

using System.Text.Json;

namespace GridDesk;

// Reads RdDock's appearance settings so the desktop grid can mirror the dock in one click.
internal static class RdDockSync
{
    internal static string? FindConfig()
    {
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach(var folder in new[]{"RdDock","GlassDock"})
        {
            var path=Path.Combine(local,folder,"config.json");
            if(File.Exists(path))return path;
        }
        return null;
    }

    internal static Appearance? ReadConfig(string? path,Appearance current)
    {
        if(string.IsNullOrEmpty(path) || !File.Exists(path))return null;
        try { return Parse(File.ReadAllText(path),current); }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    internal static Appearance? Parse(string json,Appearance current)
    {
        using var doc=JsonDocument.Parse(json);
        return Map(doc.RootElement,current);
    }

    internal static Appearance? Map(JsonElement root,Appearance current)
    {
        if(root.ValueKind!=JsonValueKind.Object)return null;
        var next=current;
        bool any=false;

        if(root.TryGetProperty("Theme",out var theme) && theme.ValueKind==JsonValueKind.String &&
           theme.GetString() is "Light" or "Dark" or "System")
        {
            next=next with{Theme=theme.GetString()!};any=true;
        }
        if(root.TryGetProperty("DarkBlack",out var darkBlack) && darkBlack.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            next=next with{Black=darkBlack.GetBoolean()};any=true;
        }
        if(root.TryGetProperty("Accent",out var accent) && accent.ValueKind==JsonValueKind.String)
        {
            string? hex=accent.GetString();
            if(hex is {Length:7} && hex[0]=='#' && hex.Skip(1).All(Uri.IsHexDigit))
            {
                next=next with{Accent=hex.ToUpperInvariant()};any=true;
            }
        }
        if(root.TryGetProperty("Material",out var material) && material.ValueKind==JsonValueKind.String &&
           material.GetString() is "Acrylic" or "Frosted" or "Clear" or "Solid")
        {
            next=next with{Material=material.GetString()!};any=true;
        }
        if(root.TryGetProperty("Tone",out var tone) && tone.ValueKind==JsonValueKind.String &&
           tone.GetString() is "Neutral" or "Cool" or "Warm" or "Accent")
        {
            next=next with{Tone=tone.GetString()!};any=true;
        }
        if(root.TryGetProperty("BackgroundOpacity",out var opacity) && opacity.ValueKind==JsonValueKind.Number &&
           opacity.TryGetDouble(out double value) && !double.IsNaN(value) && !double.IsInfinity(value))
        {
            next=next with{Transparency=Math.Clamp(100-(int)Math.Round(value*100),15,85)};any=true;
        }
        if(root.TryGetProperty("DockRadius",out var radius) && radius.ValueKind==JsonValueKind.Number &&
           radius.TryGetDouble(out double r) && !double.IsNaN(r) && !double.IsInfinity(r))
        {
            next=next with{Radius=Math.Clamp((int)Math.Round(r),0,32)};any=true;
        }
        if(root.TryGetProperty("GlassBorderEnabled",out var border) && border.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            next=next with{GlassBorder=border.GetBoolean()};any=true;
        }
        return any?next.Validated():null;
    }
}

using System.IO;

namespace GridDesk;

internal static class DragData
{
    // Every drag keeps its GridDesk private format and additionally publishes standard CF_HDROP/FileDrop
    // data with a copy-only preferred effect when the dragged entry is a real file or folder.
    public static DataObject Create(string? filePath, params (string Format, object Value)[] entries)
    {
        var data = new DataObject();
        foreach (var (format, value) in entries)
            data.SetData(format, value);
        if (DragPayload.SingleAbsoluteFile(filePath) is { } files)
        {
            data.SetData(DataFormats.FileDrop, files);
            data.SetData(DesktopDragFormats.PreferredDropEffect, new MemoryStream(DragPayload.PreferredDropEffectBytes()));
        }
        return data;
    }
}

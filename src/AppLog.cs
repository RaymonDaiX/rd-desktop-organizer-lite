using System.Globalization;
using System.Text;

namespace GridDesk;

// Lightweight, thread-safe runtime log. Never throws into the UI thread.
// Path: %LOCALAPPDATA%\GridDesk\app.log, rotated to app.log.1 above 512 KB.
internal static class AppLog
{
    internal const long MaxBytes = 512 * 1024;
    internal const string FileName = "app.log";
    internal const string BackupName = "app.log.1";
    static readonly object gate = new();
    static string? root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GridDesk");

    internal static string? Directory
    {
        get { lock (gate) return root; }
    }

    internal static string? FilePath
    {
        get
        {
            lock (gate)
                return string.IsNullOrEmpty(root) ? null : Path.Combine(root!, FileName);
        }
    }

    // Configure writes to the supplied folder; null disables logging (used by preview tests).
    internal static void Configure(string? directory)
    {
        try
        {
            lock (gate) root = string.IsNullOrWhiteSpace(directory) ? null : directory;
        }
        catch
        {
            // Logging must never affect the application.
        }
    }

    internal static void Info(string message) => Write("INFO", message);
    internal static void Warn(string message) => Write("WARN", message);
    internal static void Error(string message) => Write("ERROR", message);
    internal static void Error(string message, Exception? exception) =>
        Write("ERROR", exception == null ? message : message + " | " + exception.GetType().Name + ": " + exception.Message);

    static void Write(string level, string message)
    {
        try
        {
            lock (gate)
            {
                if (string.IsNullOrEmpty(root)) return;
                System.IO.Directory.CreateDirectory(root!);
                string path = Path.Combine(root!, FileName);
                string text = (message ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                    + " [" + level + "] " + text + Environment.NewLine;
                byte[] bytes = Encoding.UTF8.GetBytes(line);
                long length = File.Exists(path) ? new FileInfo(path).Length : 0;
                if (length > 0 && length + bytes.Length > MaxBytes)
                {
                    string backup = Path.Combine(root!, BackupName);
                    try { File.Move(path, backup, true); }
                    catch
                    {
                        try { File.Copy(path, backup, true); File.Delete(path); }
                        catch { /* Keep appending if rotation is blocked by another reader. */ }
                    }
                    length = File.Exists(path) ? new FileInfo(path).Length : 0;
                }
                if (bytes.Length > MaxBytes)
                {
                    // Keep the log bounded even if a caller passes an oversized message.
                    int keep = (int)Math.Max(0, MaxBytes - 128);
                    bytes = Encoding.UTF8.GetBytes(line.Substring(0, Math.Min(line.Length, keep / 2)) + Environment.NewLine);
                }
                using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                stream.Write(bytes, 0, bytes.Length);
            }
        }
        catch
        {
            // Logging must never throw into the application.
        }
    }
}

namespace GridDesk;

internal static class AppIdentity
{
    public const string ProductName = "Rd桌面整理（开源基础版）";
    public const string Author = "RaymonDaiX";
    public const string Email = "Raymondaix@outlook.com";
    public const string License = "MIT";
    public const string Copyright = "Copyright (c) 2026 RaymonDaiX";

    // 与完整版 %LOCALAPPDATA%\GridDesk、互斥量及自启动项保持隔离。
    public const string DataFolderName = "GridDeskOpen";
    public const string MutexName = @"Local\GridDeskOpen_Desktop_v1";
    public const string ActivateEventName = @"Local\GridDeskOpen_Open_v1";
    public const string StartupValueName = "GridDeskOpen";
    public const string PreviewFolderPrefix = "GridDeskOpen-Preview-";

    public static string DataFolder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DataFolderName);
}

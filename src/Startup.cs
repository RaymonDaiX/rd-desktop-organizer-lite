using Microsoft.Win32;
namespace GridDesk;
internal static class Startup
{
    const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command=>$"\"{Environment.ProcessPath}\" --startup";
    public static bool Enabled
    {
        get
        {
            using var key=Registry.CurrentUser.OpenSubKey(Key);
            return string.Equals(key?.GetValue(AppIdentity.StartupValueName) as string,Command,StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key=Registry.CurrentUser.CreateSubKey(Key);
            if(value)key.SetValue(AppIdentity.StartupValueName,Command,RegistryValueKind.String);
            else if(Enabled)key.DeleteValue(AppIdentity.StartupValueName,false);
        }
    }
}

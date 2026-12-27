using System;
using System.IO;

namespace Pc_Cockpit.Models;

public static class GlobalAppData
{
    public enum ConnectionType
    {
        Wifi,
        Ethernet,
        Hotspot,
        Other,
        None
    }
    
    public static readonly object _sync = new();
    public static string AppName = "PC_Cockpit";
    private static string LocalFolderDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
    public static string AppErrorLogAddress = Path.Combine(LocalFolderDir, "Error_temporary.json");
    public static string AppUsageLogAddress = Path.Combine(LocalFolderDir, "SystemUsage.json");
    public static string AppActivityUsageLogAddress = Path.Combine(LocalFolderDir, "AppUsage.json");
    public static string AppPreferenceLogAddress = Path.Combine(LocalFolderDir, "Preference_temporary.json");

    public static void dir_and_FileCreate()
    {
        if (!Directory.Exists(LocalFolderDir))
            Directory.CreateDirectory(LocalFolderDir);
        if (!File.Exists(AppErrorLogAddress))
            File.Create(AppErrorLogAddress);
        if (!File.Exists(AppUsageLogAddress))
            File.Create(AppUsageLogAddress);
        if (!File.Exists(AppActivityUsageLogAddress))
            File.Create(AppActivityUsageLogAddress);
        if (!File.Exists(AppPreferenceLogAddress))
            File.Create(AppPreferenceLogAddress);
    }
}
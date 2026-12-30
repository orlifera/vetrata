using System;
using Microsoft.Win32;

namespace Kit;

/// Opens the app when the user signs in, through the list that Settings > Apps > Startup shows.
public static class Startup
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public static bool On
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run); if (k?.GetValue(Host.Name) == null) return false;
            using var a = Registry.CurrentUser.OpenSubKey(Approved); return a?.GetValue(Host.Name) is not byte[] { Length: > 0 } b || (b[0] & 1) == 0; // an odd first byte: switched off by the user
        }
        set
        {
            if (Host.CustomData != null) return;
            using var k = Registry.CurrentUser.CreateSubKey(Run); using var a = Registry.CurrentUser.CreateSubKey(Approved);
            if (value) k.SetValue(Host.Name, $"\"{Environment.ProcessPath}\""); else k.DeleteValue(Host.Name, false);
            a.DeleteValue(Host.Name, false);
        }
    }
}

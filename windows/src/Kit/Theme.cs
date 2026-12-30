using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace Kit;

/// Light or dark, and the glass of Windows 11.
public static class Theme
{
    static int Read(string name) { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"); return k?.GetValue(name) is int v ? v : 1; }
    /// NAME_LOOK=dark or light decides in tests.
    public static bool Dark => Host.Env("LOOK") is { } l ? l == "dark" : Read("AppsUseLightTheme") == 0;
    public static bool DarkTaskbar => Read("SystemUsesLightTheme") == 0;
    public static bool Glass => Environment.OSVersion.Version.Build >= 22621 && Read("EnableTransparency") != 0;
    public static bool Still => !SystemParameters.ClientAreaAnimation;
    public static Color Text => Dark ? Colors.White : Color.FromRgb(26, 26, 26);
    public static Color Faint => Color.FromArgb(150, Text.R, Text.G, Text.B);
    public static Color Back => Dark ? Color.FromRgb(44, 44, 44) : Color.FromRgb(243, 243, 243);

    /// Rounded corners and acrylic for a borderless window; a plain colour where Windows has no acrylic.
    /// Call it once the window has a handle, and again when the theme changes.
    public static void Dress(Window w, bool rounded = true)
    {
        var h = new WindowInteropHelper(w).Handle; if (h == IntPtr.Zero || HwndSource.FromHwnd(h) is not { CompositionTarget: { } target }) return;
        int dark = Dark ? 1 : 0, corner = rounded ? Native.DWMWCP_ROUND : 1, kind = Glass ? 3 : 1;
        Native.DwmSetWindowAttribute(h, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, 4);
        Native.DwmSetWindowAttribute(h, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, 4);
        Native.DwmSetWindowAttribute(h, Native.DWMWA_SYSTEMBACKDROP_TYPE, ref kind, 4);
        if (Glass) { var m = new Native.MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 }; Native.DwmExtendFrameIntoClientArea(h, ref m); target.BackgroundColor = Colors.Transparent; w.Background = Brushes.Transparent; }
        else { target.BackgroundColor = Back; w.Background = new SolidColorBrush(Back); }
    }
}

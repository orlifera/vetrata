using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace Kit;

/// A display, in real pixels. Scale is 1.5 for 150%.
public sealed record Display(IntPtr Handle, string Id, Native.RECT Bounds, Native.RECT Work, bool Primary, double Scale)
{
    public static List<Display> All() => Forms.Screen.AllScreens.Select(s => At(new Native.POINT { X = s.Bounds.X + s.Bounds.Width / 2, Y = s.Bounds.Y + s.Bounds.Height / 2 })).ToList();
    public static Display UnderPointer() { Native.GetCursorPos(out var p); return At(p); }
    public static Display Of(IntPtr window) => Read(Native.MonitorFromWindow(window, Native.MONITOR_DEFAULTTONEAREST));
    static Display At(Native.POINT p) => Read(Native.MonitorFromPoint(p, Native.MONITOR_DEFAULTTONEAREST));
    static Display Read(IntPtr m)
    {
        var i = new Native.MONITORINFOEX { cbSize = Marshal.SizeOf<Native.MONITORINFOEX>() }; Native.GetMonitorInfo(m, ref i);
        Native.GetDpiForMonitor(m, 0, out var dpi, out _);
        return new Display(m, i.szDevice, i.rcMonitor, i.rcWork, (i.dwFlags & 1) != 0, dpi / 96.0);
    }
}

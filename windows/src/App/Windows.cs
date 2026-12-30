using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Kit;
using Vetrata.Core;

namespace Vetrata;

/// Lists windows, brings one to the front, and learns their icons and folders ahead of time.
static class Windows
{
    static readonly Worker slow = new("learn"), front = new("switch");
    static readonly ConcurrentDictionary<nint, (BitmapSource? Small, BitmapSource? Large)> icons = new();
    static readonly ConcurrentDictionary<string, BitmapSource?> files = new(StringComparer.OrdinalIgnoreCase);
    static volatile Dictionary<nint, string> folders = [];
    static int turn, switching; static nint last;
    /// A window was chosen, and Windows has not brought it to the front yet.
    public static bool Switching => Volatile.Read(ref switching) > 0;

    /// The windows of this virtual desktop, front to back.
    public static List<Pane> List()
    {
        var all = new List<Pane>(); var known = folders;
        Native.EnumWindows((h, _) =>
        {
            if (Native.IsWindowVisible(h) && Native.ProcessId(h) != Environment.ProcessId)
            {
                Native.GetWindowRect(h, out var r); bool small = Native.IsIconic(h); var title = Native.Title(h);
                if (new WindowFacts(true, Native.IsCloaked(h), (long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE), Top(h) == h, Native.ClassName(h), title, r.Width, r.Height, small).Listed)
                    all.Add(new(h, title, "", known.GetValueOrDefault(h), small));
            }
            return true;
        }, 0);
        return all;
    }
    /// The window that stands for a dialog and whatever else belongs to it: the first owner that people can see. Often itself.
    public static nint Top(nint h)
    {
        nint top = h;
        for (nint o = Native.GetWindow(h, Native.GW_OWNER); o != 0; o = Native.GetWindow(o, Native.GW_OWNER))
            if (Native.IsWindowVisible(o) && Native.Title(o).Length > 0 && (Native.IsIconic(o) || (Native.GetWindowRect(o, out var r) && r.Width > 1 && r.Height > 1))) top = o;
        return top;
    }

    public static BitmapSource? Small(nint h) => icons.TryGetValue(h, out var i) ? i.Small ?? i.Large : null;
    public static BitmapSource? Large(nint h) => icons.TryGetValue(h, out var i) ? i.Large ?? i.Small : null;
    public static bool Knows(nint h) => icons.ContainsKey(h);

    public static void Later(Action a) => slow.Do(a);
    /// Reads the icons of windows that are new, and what the Explorer windows show. `done` runs on the worker's thread.
    public static void Learn(Action? done = null) => slow.Do(() =>
    {
        var all = List(); var here = all.Select(p => p.Window).ToHashSet();
        foreach (var gone in icons.Keys.Where(h => !Native.IsWindow(h)).ToList()) icons.TryRemove(gone, out _);
        foreach (var p in all) if (!icons.ContainsKey(p.Window)) icons[p.Window] = Read(p.Window);
        if (all.Any(p => Native.ClassName(p.Window) == "CabinetWClass")) folders = Explorer(); else if (folders.Count > 0) folders = [];
        done?.Invoke();
    });
    static (BitmapSource?, BitmapSource?) Read(nint h)
    {
        if (Native.ClassName(h) == "ApplicationFrameWindow" && Native.AppId(h) is { Length: > 0 } id) { var i = File($@"shell:AppsFolder\{id}"); if (i != null) return (i, i); }
        BitmapSource? small = null;
        foreach (int kind in new[] { 1, 2, 0 }) // the large one, then the small ones
        {
            if (small == null && Native.SendMessageTimeout(h, Native.WM_GETICON, kind, 0, 2 /* not if it hangs */, 100, out var icon) != 0 && icon != 0) small = FromIcon(icon);
        }
        if (small == null && Native.GetClassLongPtr(h, -14) is var c and not 0) small = FromIcon(c);
        return (small, Native.ProgramOf(Native.ProcessId(h)) is { } path ? File(path) : null);
    }
    static BitmapSource? FromIcon(nint icon) { try { var b = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, null); b.Freeze(); return b; } catch (Exception e) when (e is ArgumentException or System.Runtime.InteropServices.COMException) { return null; } }
    /// The icon of a program file, large.
    public static BitmapSource? File(string name) => files.GetOrAdd(name, n =>
    {
        var h = Native.ShellIcon(n, 96); if (h == 0) return null;
        try { var b = Imaging.CreateBitmapSourceFromHBitmap(h, 0, Int32Rect.Empty, null); b.Freeze(); return b; } finally { Native.DeleteObject(h); }
    });
    /// The folder of every Explorer window. One with several tabs shows the tab its title names.
    static Dictionary<nint, string> Explorer()
    {
        var found = new Dictionary<nint, string>(); if (Type.GetTypeFromProgID("Shell.Application") is not { } t || Activator.CreateInstance(t) is not { } shell) return found;
        try
        {
            dynamic windows = ((dynamic)shell).Windows();
            for (int i = 0, n = windows.Count; i < n; i++)
            {
                try
                {
                    dynamic? w = windows.Item(i); if (w == null) continue;
                    nint h = (nint)Convert.ToInt64((object)w.HWND); string url = w.LocationURL ?? "", name = w.LocationName ?? "";
                    if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || !u.IsFile) continue;
                    if (!found.ContainsKey(h) || (name.Length > 0 && Native.Title(h).StartsWith(name, StringComparison.CurrentCultureIgnoreCase))) found[h] = u.LocalPath.TrimEnd('\\');
                }
                catch (Exception e) when (e is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or System.Runtime.InteropServices.COMException or FormatException or InvalidCastException) { } // it closed meanwhile
            }
        }
        finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(shell); }
        return found;
    }

    /// Brings a window to the front. `released`: Alt is on its way up, and the program in front now must hear it first.
    public static void Focus(nint h, bool released)
    {
        int me = Interlocked.Increment(ref turn); Interlocked.Increment(ref switching);
        front.Do(() =>
        {
            try
            {
                var time = Stopwatch.StartNew();
                while (released && Native.Held(Native.VK_MENU) && time.ElapsedMilliseconds < 100) Thread.Sleep(1);
                nint from = Native.GetForegroundWindow(), previous = last; last = h;
                if (Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_RESTORE);
                for (int i = 0; i < 8 && me == Volatile.Read(ref turn) && Native.IsWindow(h); i++)
                {
                    // Something else came to the front in the meantime, and that is what the person wants now.
                    if (i > 0 && Native.GetForegroundWindow() is var f and not 0 && f != from && Top(f) != previous) return;
                    // A program with a question open takes the front with that.
                    var popup = Native.GetLastActivePopup(h); if (!Native.IsWindowVisible(popup)) popup = h;
                    Native.SendStill(); Native.SetForegroundWindow(popup); if (i > 2) Native.SwitchToThisWindow(popup, true);
                    for (int n = 0; n < 12; n++) { if (InFront(h)) { if (Host.CustomData != null) Host.Log($"in front after {time.ElapsedMilliseconds} ms, try {i + 1}"); return; } Thread.Sleep(5); }
                }
                if (me == Volatile.Read(ref turn)) Host.Log($"could not bring a window to the front: {Native.ClassName(h)}");
            }
            finally { Interlocked.Decrement(ref switching); }
        });
    }
    static bool InFront(nint h) => Native.GetForegroundWindow() is var f and not 0 && !Native.IsIconic(h) && Top(f) == h;
}

using System;
using System.Collections.Generic;
using System.Windows.Interop;

namespace Kit;

/// A hidden window for shortcuts and for messages between the apps.
public static class Messages
{
    static readonly Dictionary<int, Action> all = new();
    static readonly Dictionary<int, Action> keys = new();
    static readonly List<HwndSourceHook> hooks = new();
    static readonly Lazy<HwndSource> window = new(() =>
    {
        // A top-level window, never shown: message-only windows do not get broadcasts.
        var w = new HwndSource(new HwndSourceParameters($"{Host.Name}.messages") { WindowStyle = unchecked((int)Native.WS_POPUP), ExtendedWindowStyle = (int)Native.WS_EX_TOOLWINDOW, Width = 0, Height = 0 });
        w.AddHook(Hear); return w;
    });
    public static IntPtr Handle => window.Value.Handle;

    static IntPtr Hear(IntPtr h, int message, IntPtr w, IntPtr l, ref bool handled)
    {
        if (message == Native.WM_HOTKEY && keys.TryGetValue((int)w, out var key)) { key(); handled = true; }
        else if (all.TryGetValue(message, out var a)) a();
        foreach (var x in hooks) x(h, message, w, l, ref handled);
        return IntPtr.Zero;
    }
    /// Every message of the hidden window, such as WM_SETTINGCHANGE or WM_POWERBROADCAST.
    public static void Watch(HwndSourceHook hook) { _ = Handle; hooks.Add(hook); }
    /// Hears Post(name) of any of the apps.
    public static void On(string name, Action a) { _ = Handle; all[(int)Native.RegisterWindowMessage(name)] = a; }
    public static void Post(string name) => Native.PostMessage(Native.HWND_BROADCAST, Native.RegisterWindowMessage(name), IntPtr.Zero, IntPtr.Zero);
    /// A shortcut that works in every app. False when another program has it.
    public static bool HotKey(uint modifiers, System.Windows.Input.Key key, Action a)
    {
        int id = keys.Count + 1; keys[id] = a;
        return Native.RegisterHotKey(Handle, id, modifiers | Native.MOD_NOREPEAT, (uint)System.Windows.Input.KeyInterop.VirtualKeyFromKey(key));
    }
}

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Kit;

public static unsafe partial class Native
{
    public const int WH_KEYBOARD_LL = 13, LLKHF_ALTDOWN = 0x20, LLKHF_UP = 0x80, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C;
    public const int WM_QUIT = 0x0012, WM_NCACTIVATE = 0x0086, WM_INPUT = 0x00FF, WM_GETICON = 0x007F, SW_HIDE = 0, SW_SHOWNOACTIVATE = 4, SW_RESTORE = 9, DWMWA_EXTENDED_FRAME_BOUNDS = 9, DWMWA_CLOAK = 13;

    [StructLayout(LayoutKind.Sequential)] public struct KEY { public int Code, Scan, Flags; public uint Time; public nuint Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public nint Window; public uint Message; public nint W, L; public uint Time; public POINT Point; public uint Private; }
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate nint HookProc(int code, nint w, KEY* k);
    [DllImport("user32.dll", SetLastError = true)] public static extern nint SetWindowsHookEx(int kind, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] public static extern nint CallNextHookEx(nint hook, int code, nint w, KEY* k);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern nint GetModuleHandle(string? name);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, nint window, uint from, uint to);
    [DllImport("user32.dll")] public static extern nint DispatchMessage(ref MSG m);
    [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint thread, uint message, nint w, nint l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    public static bool Held(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    // INPUT, with room for its largest member on 64-bit Windows.
    [StructLayout(LayoutKind.Explicit, Size = 40)] struct INPUT { [FieldOffset(0)] public int Type; [FieldOffset(8)] public ushort Key; [FieldOffset(12)] public uint Flags; [FieldOffset(24)] public nuint Extra; }
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, INPUT* all, int size);
    /// Marks the keys that Vetrata itself sends.
    public const nuint Mark = 0x56455452;
    /// Presses and releases a key that no keyboard has. With another key pressed in between, letting go of Alt does not open a program's menu.
    public static void SendNothing()
    {
        var two = stackalloc INPUT[2]; two[0] = new() { Type = 1, Key = 0xE8, Extra = Mark }; two[1] = new() { Type = 1, Key = 0xE8, Flags = 2, Extra = Mark };
        SendInput(2, two, sizeof(INPUT));
    }
    /// A mouse event that does nothing. Windows lets the program that sent the last input bring a window to the front.
    public static void SendStill() { var one = stackalloc INPUT[1]; one[0] = default; SendInput(1, one, sizeof(INPUT)); }

    [StructLayout(LayoutKind.Sequential)] public struct RAWINPUTDEVICE { public ushort Page, Usage; public uint Flags; public nint Window; }
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE* all, uint count, uint size);

    [DllImport("user32.dll")] public static extern nint DefWindowProc(nint h, uint message, nint w, nint l);
    [DllImport("user32.dll")] public static extern nint GetLastActivePopup(nint h);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(nint h, int command);
    [DllImport("user32.dll")] public static extern void SwitchToThisWindow(nint h, bool altTab);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] public static extern nint GetClassLongPtr(nint h, int index);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int attribute, out RECT value, int size);
    /// The window as people see it, without the invisible edges that Windows adds for the mouse.
    public static RECT Visible(nint h) => DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT r, sizeof(RECT)) == 0 ? r : GetWindowRect(h, out r) ? r : default;

    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct THUMBNAIL { public uint What; public RECT To, From; public byte Opacity; public int Shown, ClientOnly; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int Width, Height; }
    [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(nint to, nint from, out nint thumbnail);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(nint thumbnail);
    [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(nint thumbnail, ref THUMBNAIL p);
    [DllImport("dwmapi.dll")] public static extern int DwmQueryThumbnailSourceSize(nint thumbnail, out SIZE size);

    // Icons.
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out nint bitmap); }
    [StructLayout(LayoutKind.Sequential)] struct PROPERTYKEY { public Guid Set; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort Type; public ushort A, B, C; public nint Value; public nint More; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string name, nint bind, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? item);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(nint h, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT v);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(nint o);

    /// The icon of a program file, or of an app from the Store as "shell:AppsFolder\id". The caller deletes the bitmap.
    public static nint ShellIcon(string name, int size)
    {
        var id = typeof(IShellItemImageFactory).GUID; if (SHCreateItemFromParsingName(name, 0, ref id, out var f) != 0 || f == null) return 0;
        try { return f.GetImage(new SIZE { Width = size, Height = size }, 4 /* the icon, not a preview */, out var b) == 0 ? b : 0; } finally { Marshal.ReleaseComObject(f); }
    }
    /// What the taskbar knows the window's app by. The windows of Store apps all belong to one program, so its file says nothing.
    public static string? AppId(nint h)
    {
        var id = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreForWindow(h, ref id, out var s) != 0 || s == null) return null;
        try
        {
            var k = new PROPERTYKEY { Set = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 }; if (s.GetValue(ref k, out var v) != 0) return null;
            var text = v.Type == 31 ? Marshal.PtrToStringUni(v.Value) : null; PropVariantClear(ref v); return text;
        }
        finally { Marshal.ReleaseComObject(s); }
    }
}

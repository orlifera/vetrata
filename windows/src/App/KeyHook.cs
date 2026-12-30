using System;
using System.Threading;
using Kit;
using Vetrata.Core;
using Forms = System.Windows.Forms;

namespace Vetrata;

/// Hears the keys before the programs do. It has a thread of its own that does nothing else, because Windows waits for the
/// answer to every key, and takes a slow hook away without a word. When this process ends, however it ends, the hook goes
/// with it and Windows' own Alt+Tab is back.
sealed unsafe class KeyHook : IDisposable
{
    readonly Keys keys = new(); readonly Action<KeyAction> tell; readonly Native.HookProc proc;
    Thread? thread; uint id; nint hook; long heard, asked; int stall, slow, raw;
    /// How many times it had to be put back.
    public int Returned { get; private set; }

    /// `tell` is called on the hook's thread and must return at once.
    public KeyHook(Action<KeyAction> tell) { this.tell = tell; proc = Hear; }
    public bool On => thread != null;

    public void Start()
    {
        if (thread != null) return;
        var ready = new ManualResetEventSlim(); thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "keys", Priority = ThreadPriority.Highest };
        thread.Start(); ready.Wait();
    }
    public void Dispose() { if (thread == null) return; Native.PostThreadMessage(id, Native.WM_QUIT, 0, 0); thread.Join(1000); thread = null; keys.Open = false; }
    /// The board has closed for another reason than a key.
    public void Close() => keys.Open = false;
    /// The interface has taken up the last request.
    public void Answered() => Volatile.Write(ref asked, 0);
    /// For the tests: makes the hook too slow for Windows, for this many keys.
    public void Stall(int count) { slow = raw = 0; Volatile.Write(ref stall, count); }
    /// For the tests: takes the hook away, as Windows does.
    public void Lose() => Native.PostThreadMessage(id, Lost, 0, 0);
    const uint Lost = 0x8001;

    void Run(ManualResetEventSlim ready)
    {
        id = Native.GetCurrentThreadId(); heard = Environment.TickCount64;
        using var ear = new Ear(this); Put(); ready.Set();
        while (Native.GetMessage(out var m, 0, 0, 0) > 0) if (m.Window == 0 && m.Message == Lost) Native.UnhookWindowsHookEx(hook); else Native.DispatchMessage(ref m);
        Native.UnhookWindowsHookEx(hook); hook = 0;
    }
    void Put()
    {
        hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);
        if (hook == 0) Host.Log($"no keyboard hook: error {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}");
    }

    nint Hear(int code, nint w, Native.KEY* k)
    {
        if (code < 0) return Native.CallNextHookEx(0, code, w, k);
        long now = Environment.TickCount64; heard = now;
        if (k->Extra != Native.Mark)
        {
            if (stall > 0) { stall--; Host.Log($"slow answer {++slow}, {raw} keys by the other way"); Thread.Sleep(1500); heard = Environment.TickCount64; return Native.CallNextHookEx(0, code, w, k); }
            int key = k->Code; bool up = (k->Flags & Native.LLKHF_UP) != 0, alt = (k->Flags & Native.LLKHF_ALTDOWN) != 0, shift = false, other = false, down = false;
            if (keys.Cares(key, up))
            {
                shift = Native.Held(Native.VK_SHIFT); other = Native.Held(Native.VK_CONTROL) || Native.Held(Native.VK_LWIN) || Native.Held(Native.VK_RWIN); down = Native.Held(key);
                // The interface never answered the last time: better Windows' own switcher than none.
                if (!keys.Open && asked != 0 && now - asked > 1500) return Native.CallNextHookEx(0, code, w, k);
            }
            var (action, keep) = keys.Read(key, up, alt, shift, other, down, now);
            if (action is KeyAction.Open or KeyAction.OpenBack) { Volatile.Write(ref asked, now); Native.SendNothing(); }
            if (action != KeyAction.None) tell(action);
            if (keep) return 1;
        }
        return Native.CallNextHookEx(0, code, w, k);
    }

    /// Raw input tells that a key was pressed by another way than the hook. A key that came this way and not through the
    /// hook means that Windows has taken the hook away. Which key it was is never read.
    sealed class Ear : Forms.NativeWindow, IDisposable
    {
        readonly KeyHook owner;
        public Ear(KeyHook owner)
        {
            this.owner = owner; CreateHandle(new Forms.CreateParams { Caption = "Vetrata.keys", Parent = -3 }); // a window for messages only
            var d = stackalloc Native.RAWINPUTDEVICE[1]; d[0] = new() { Page = 1, Usage = 6, Flags = 0x100 /* also in the background */, Window = Handle };
            if (!Native.RegisterRawInputDevices(d, 1, (uint)sizeof(Native.RAWINPUTDEVICE))) Host.Log("no raw input: a lost hook will not be noticed");
        }
        protected override void WndProc(ref Forms.Message m)
        {
            if (m.Msg == Native.WM_INPUT) owner.raw++;
            if (m.Msg == Native.WM_INPUT && Environment.TickCount64 - owner.heard > 1000) owner.Again();
            base.WndProc(ref m);
        }
        public void Dispose() => DestroyHandle();
    }
    void Again()
    {
        Native.UnhookWindowsHookEx(hook); Put(); heard = Environment.TickCount64; Returned++; stall = 0;
        if (Returned <= 20) Host.Log("Windows had taken the keyboard hook away; it is back");
    }
}

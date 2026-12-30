using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Kit;
using Vetrata.Core;

namespace Vetrata;

/// Takes over Alt+Tab: hears the keys, shows the board and goes to the chosen window.
sealed class Switcher
{
    readonly Store<AppState> store; readonly KeyHook hook; readonly BoardWindow window; readonly Recent recent = new(); readonly Native.WinEventProc hear;
    readonly DispatcherTimer show = new(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(120) }, held = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly Dictionary<KeyAction, Action> acts = [];
    Board board = new(); nint chosen; bool open; volatile IReadOnlyList<Project> projects = []; Stopwatch time = new();

    public Switcher(Store<AppState> store)
    {
        this.store = store; window = new(Click); foreach (var a in Enum.GetValues<KeyAction>()) acts[a] = () => Act(a);
        var d = Dispatcher.CurrentDispatcher; hook = new(a => d.BeginInvoke(DispatcherPriority.Send, acts[a]));
        // A quick press switches without showing anything.
        show.Tick += (_, _) => { show.Stop(); if (!open) return; window.Reveal(); Note($"board shown after {time.ElapsedMilliseconds} ms"); foreach (var t in window.Where()) Note(t); };
        // In case Alt went up while nobody could hear it, for example on the screen that asks for an administrator.
        held.Tick += (_, _) => { if (open && !Native.Held(Native.VK_MENU)) { hook.Close(); Choose(false); } };
        hear = (_, e, w, thing, _, _, _) => { if (thing == Native.OBJID_WINDOW) Hear(e, w); };
    }
    public void Start()
    {
        Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, 0, hear, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS);
        Native.SetWinEventHook(Native.EVENT_SYSTEM_MINIMIZESTART, Native.EVENT_SYSTEM_MINIMIZESTART, 0, hear, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS);
        recent.Used(Windows.Top(Native.GetForegroundWindow()));
        store.Changed += Refresh; var d = Dispatcher.CurrentDispatcher; Learn(() => d.BeginInvoke(DispatcherPriority.Background, Rehearse));
        if (Host.CustomData != null) { Messages.On("app.vetrata.test.stall", () => hook.Stall(30)); Messages.On("app.vetrata.test.lose", hook.Lose); }
        Refresh();
    }
    void Refresh() { if (store.State.On) hook.Start(); else { hook.Dispose(); Close(); } Learn(); }
    void Learn(Action? done = null) { var parents = store.State.Parents; Windows.Later(() => projects = Projects.Find(parents)); Windows.Learn(done); }
    void Hear(uint e, nint w)
    {
        if (e == Native.EVENT_SYSTEM_MINIMIZESTART) { recent.Left(w); return; }
        w = Windows.Top(w); if (w == 0) return;
        if (!Windows.Switching) recent.Used(w); // what comes to the front on the way to the chosen window was not used
        if (!Windows.Knows(w)) Windows.Learn();
    }
    /// Once, out of sight, so that the first board is as quick as the others.
    void Rehearse()
    {
        if (open) return;
        var all = Windows.List(); if (all.Count == 0) return;
        var d = Display.UnderPointer(); window.Prepare(Lay(all, d), all[0].Window, d); window.Hide();
    }
    Board Lay(List<Pane> all, Display d) => new(Projects.Sort(all, projects), d.Work.Width / d.Scale * 0.9, d.Work.Height / d.Scale * 0.86);

    void Act(KeyAction a)
    {
        switch (a)
        {
            case KeyAction.Open: Begin(false); break;
            case KeyAction.OpenBack: Begin(true); break;
            case KeyAction.Next: Go(Move.Next); break;
            case KeyAction.Previous: Go(Move.Previous); break;
            case KeyAction.Up: Go(Move.Up); break;
            case KeyAction.Down: Go(Move.Down); break;
            case KeyAction.Choose: Choose(true); break;
            case KeyAction.Cancel: Close(); break;
        }
    }
    void Begin(bool back)
    {
        hook.Answered(); if (open) Close(); time = Stopwatch.StartNew();
        // During a very quick second press the window chosen before may still be on its way.
        nint front; if (Windows.Switching) front = chosen; else { front = Windows.Top(Native.GetForegroundWindow()); recent.Used(front); }
        var all = recent.Sort(Windows.List()); if (all.Count == 0) { hook.Close(); return; }
        var d = Display.UnderPointer(); board = Lay(all, d); var order = board.Order;
        chosen = back ? order[^1].Window : Recent.Start(all, front); open = true;
        window.Prepare(board, chosen, d); if (!all.TrueForAll(p => Windows.Knows(p.Window))) { var here = Dispatcher.CurrentDispatcher; Windows.Learn(() => here.BeginInvoke(window.Icons)); }
        Note($"board ready in {time.ElapsedMilliseconds} ms, starts at {chosen}: {string.Join(" ", board.Rows.Select(r => string.Join(" ", r.Select(g => $"{g.Name ?? "-"}[{string.Join(",", g.Panes.Select(p => p.Window))}]"))))}");
        show.Interval = TimeSpan.FromMilliseconds(Math.Max(1, 120 - time.ElapsedMilliseconds)); show.Start(); held.Start();
    }
    /// The live test reads these.
    static void Note(string s) { if (Host.CustomData != null) Host.Log(s); }
    void Go(Move m) { if (!open || board.Moved(chosen, m) is not { } to) return; chosen = to; window.Choose(to); }
    void Click(nint w) { if (!open) return; hook.Close(); chosen = w; Choose(false); }
    void Choose(bool released)
    {
        if (!open) return;
        Close(); recent.Used(chosen); Windows.Focus(chosen, released);
    }
    void Close() { if (!open) return; open = false; show.Stop(); held.Stop(); window.Hide(); Learn(); }
}

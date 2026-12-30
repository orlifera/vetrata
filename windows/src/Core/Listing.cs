namespace Vetrata.Core;

/// What decides whether a window belongs in Alt+Tab.
/// Main: it is the one that stands for its chain of owners, so a program's dialogs do not count one by one.
/// Cloaked: Windows keeps it out of sight, for example because it is on another virtual desktop.
public readonly record struct WindowFacts(bool Visible, bool Cloaked, long ExStyle, bool Main, string Class, string Title, int Width, int Height, bool Minimised)
{
    const long Tool = 0x80, App = 0x40000, NoActivate = 0x8000000;
    public bool Listed => Visible && !Cloaked && Title.Length > 0 && (Minimised || (Width > 1 && Height > 1))
        && Class is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow")
        && ((ExStyle & App) != 0 || (Main && (ExStyle & (Tool | NoActivate)) == 0));
}

/// Which windows were used last. The order on screen alone would put windows that stay on top first, used or not.
public sealed class Recent
{
    readonly List<nint> seen = [];
    public void Used(nint w) { if (w == 0) return; seen.Remove(w); seen.Insert(0, w); if (seen.Count > 300) seen.RemoveAt(300); }
    public void Left(nint w) => seen.Remove(w);
    /// `panes` come front to back. Minimised windows go last, as in Windows' own Alt+Tab.
    public List<Pane> Sort(IEnumerable<Pane> panes) =>
        [.. panes.Select((p, i) => (p, i, at: seen.IndexOf(p.Window))).OrderBy(x => x.p.Minimised).ThenBy(x => x.at < 0 ? int.MaxValue : x.at).ThenBy(x => x.i).Select(x => x.p)];
    /// The window used before this one. When none of them is in front, for example on the empty desktop, the last one used.
    public static nint Start(IReadOnlyList<Pane> sorted, nint front) => sorted.Count > 1 && sorted[0].Window == front ? sorted[1].Window : sorted[0].Window;
}

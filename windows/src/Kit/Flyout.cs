using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Kit;

/// The panel that opens from the icon next to the clock, like the ones of Windows itself. A click elsewhere closes it.
public sealed class Flyout
{
    readonly Func<UIElement> build; readonly double width;
    Window? window; Display? on; DateTime closed, opened;
    public Flyout(double width, Func<UIElement> build) { this.width = width; this.build = build; }
    public bool Open => window?.IsVisible == true;

    public void Toggle()
    {
        if (Open) { window!.Hide(); return; }
        // This click on the icon is what just closed the panel.
        if ((DateTime.UtcNow - closed).TotalMilliseconds < 350) return;
        Show();
    }
    public void Show()
    {
        if (window == null)
        {
            window = new Window { Title = Host.Name, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, SizeToContent = SizeToContent.Height, Width = width, WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000 };
            window.Deactivated += (_, _) => { // Opened from outside, the panel can lose the front at once: it stays until the next click elsewhere.
                if (Host.Env("KEEP") == null && (DateTime.UtcNow - opened).TotalMilliseconds > 500) { closed = DateTime.UtcNow; window.Hide(); } };
            window.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) window.Hide(); };
            // The window itself takes its new height only after this event.
            window.SizeChanged += (_, _) => window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, Place);
            window.SourceInitialized += (_, _) =>
            {
                var h = new WindowInteropHelper(window).Handle; // never in Alt+Tab
                Native.SetWindowLongPtr(h, Native.GWL_EXSTYLE, (IntPtr)((long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW));
            };
        }
        opened = DateTime.UtcNow; on = Display.UnderPointer(); Rebuild(); window.Show(); Theme.Dress(window); Place(); window.Activate(); Native.SetForegroundWindow(new WindowInteropHelper(window).Handle);
    }
    public void Hide() => window?.Hide();
    /// Call it when what is on show has changed. Not while a slider is being dragged.
    public void Rebuild() { if (window != null) window.Content = new System.Windows.Controls.Border { Padding = new Thickness(20), Child = build() }; }

    void Place()
    {
        if (window == null || new WindowInteropHelper(window).Handle is var h && h == IntPtr.Zero) return;
        var d = on ?? Display.UnderPointer(); Native.GetWindowRect(h, out var r); int gap = (int)(12 * d.Scale);
        // Next to the clock: the bottom right, or wherever the taskbar is.
        int x = d.Work.Right - r.Width - gap, y = d.Work.Top > d.Bounds.Top ? d.Work.Top + gap : Math.Max(d.Work.Top, d.Work.Bottom - r.Height - gap);
        if (d.Work.Left > d.Bounds.Left) x = d.Work.Left + gap;
        Native.SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }
}

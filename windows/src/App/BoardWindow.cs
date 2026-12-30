using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Kit;
using Vetrata.Core;

namespace Vetrata;

/// The board of windows. It never takes the front, so Esc leaves everything as it was. It is laid out while Windows keeps
/// it out of sight ("cloaked"), so that showing it takes no time.
sealed class BoardWindow
{
    readonly Window window; readonly nint handle; readonly Action<nint> click;
    readonly Dictionary<nint, Tile> tiles = []; readonly Dictionary<nint, nint> previews = [];
    Display display = Display.UnderPointer(); nint chosen;
    public bool Shown { get; private set; }

    public BoardWindow(Action<nint> click)
    {
        this.click = click;
        window = new Window { Title = "Vetrata board", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Focusable = false, Topmost = true, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
        handle = new WindowInteropHelper(window).EnsureHandle();
        Native.SetWindowLongPtr(handle, Native.GWL_EXSTYLE, (nint)((long)Native.GetWindowLongPtr(handle, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE));
        HwndSource.FromHwnd(handle)!.AddHook((nint _, int m, nint _, nint _, ref bool handled) => { if (m != 0x21 /* WM_MOUSEACTIVATE */) return 0; handled = true; return 3; /* a click does not bring it to the front */ });
        window.SizeChanged += (_, _) => Place(); window.DpiChanged += (_, _) => window.Dispatcher.BeginInvoke(Place);
    }
    void Cloak(bool on) { int v = on ? 1 : 0; Native.DwmSetWindowAttribute(handle, Native.DWMWA_CLOAK, ref v, 4); }

    /// Lays out the board and starts the previews, out of sight.
    public void Prepare(Board board, nint chosen, Display d)
    {
        Drop(); display = d; this.chosen = chosen; Cloak(true); Theme.Dress(window);
        // On its display first, so that WPF works with the scale of that one.
        Native.SetWindowPos(handle, 0, (d.Work.Left + d.Work.Right) / 2, (d.Work.Top + d.Work.Bottom) / 2, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        var content = Build(board, tiles, Windows.Small, Windows.Large, click, null);
        // More windows than fit even with the smallest previews.
        content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); var z = content.DesiredSize;
        double k = Math.Min(1, Math.Min(d.Work.Width / d.Scale * 0.98 / z.Width, d.Work.Height / d.Scale * 0.98 / z.Height)); if (k < 1) content.LayoutTransform = new ScaleTransform(k, k);
        window.Content = content; Mark();
        foreach (var p in board.Order) if (Native.DwmRegisterThumbnail(handle, p.Window, out var t) == 0) previews[p.Window] = t;
        window.Show(); window.UpdateLayout(); Place();
    }
    public void Reveal()
    {
        Place(); Native.SetWindowPos(handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        Native.DefWindowProc(handle, Native.WM_NCACTIVATE, 1, -1); // Windows draws glass only behind windows it takes for active
        Cloak(false); Shown = true;
    }
    public void Hide() { Cloak(true); Shown = false; window.Hide(); Drop(); window.Content = null; }
    /// Where the previews are on the screen, for the live test.
    public IEnumerable<string> Where() => tiles.Where(t => t.Value.Stage.IsVisible).Select(t => { var a = t.Value.Stage.PointToScreen(new Point(0, 0)); var b = t.Value.Stage.PointToScreen(new Point(t.Value.Stage.ActualWidth, t.Value.Stage.ActualHeight)); return $"tile {t.Key} {a.X:0} {a.Y:0} {b.X:0} {b.Y:0} preview {t.Value.Large.Visibility != Visibility.Visible}"; });
    void Drop() { foreach (var t in previews.Values) Native.DwmUnregisterThumbnail(t); previews.Clear(); tiles.Clear(); }

    public void Choose(nint w) { chosen = w; Mark(); }
    void Mark() { foreach (var (w, t) in tiles) t.Mark(w == chosen); }
    /// Icons that were not known when the board opened.
    public void Icons() { foreach (var (w, t) in tiles) t.Icon(Windows.Small(w), Windows.Large(w)); }

    /// Centres the board and puts every preview in its place. Previews are drawn by Windows itself, in real pixels, above the board.
    void Place()
    {
        if (window.Content is not FrameworkElement content || PresentationSource.FromVisual(content)?.CompositionTarget is not { } target) return;
        Native.GetWindowRect(handle, out var r);
        Native.SetWindowPos(handle, 0, (display.Work.Left + display.Work.Right - r.Width) / 2, (display.Work.Top + display.Work.Bottom - r.Height) / 2, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        foreach (var (w, t) in previews)
        {
            if (!tiles.TryGetValue(w, out var tile) || !tile.Stage.IsArrangeValid || tile.Stage.ActualWidth < 1) continue;
            // A minimised window whose picture Windows no longer has comes as little more than its title bar.
            bool ok = Native.DwmQueryThumbnailSourceSize(t, out var size) == 0 && size.Width > 1 && size.Height > 1 && !(Native.IsIconic(w) && size.Height < 60);
            tile.Preview(ok);
            if (!ok) { var none = new Native.THUMBNAIL { What = 8, Shown = 0 }; Native.DwmUpdateThumbnailProperties(t, ref none); continue; }
            var box = tile.Stage.TransformToAncestor((Visual)target.RootVisual).TransformBounds(new Rect(tile.Stage.RenderSize)); box.Transform(target.TransformToDevice);
            // Without the invisible edges that Windows keeps around a window for the mouse.
            var from = new Native.RECT { Right = size.Width, Bottom = size.Height };
            if (!Native.IsIconic(w) && Native.GetWindowRect(w, out var all) && all.Width == size.Width && all.Height == size.Height && Native.Visible(w) is { Width: > 1, Height: > 1 } v)
                from = new() { Left = Math.Max(0, v.Left - all.Left), Top = Math.Max(0, v.Top - all.Top), Right = Math.Min(size.Width, v.Right - all.Left), Bottom = Math.Min(size.Height, v.Bottom - all.Top) };
            double k = Math.Min(1.5 * display.Scale, Math.Min(box.Width / from.Width, box.Height / from.Height)); int wide = (int)(from.Width * k), high = (int)(from.Height * k), x = (int)(box.X + (box.Width - wide) / 2), y = (int)(box.Y + (box.Height - high) / 2);
            var p = new Native.THUMBNAIL { What = 1 | 2 | 4 | 8 | 16, To = new() { Left = x, Top = y, Right = x + wide, Bottom = y + high }, From = from, Opacity = 255, Shown = 1, ClientOnly = 0 };
            Native.DwmUpdateThumbnailProperties(t, ref p);
        }
    }

    /// A window on the board: its preview, icon and title.
    public sealed class Tile
    {
        public required Grid Stage { get; init; }
        public required Border Frame { get; init; }
        public required Image Small { get; init; }
        public required Image Large { get; init; }
        public void Icon(ImageSource? small, ImageSource? large) { Small.Source = small; Small.Visibility = small == null ? Visibility.Collapsed : Visibility.Visible; Large.Source = large; }
        public void Preview(bool on) => Large.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        public void Mark(bool on)
        {
            Frame.BorderBrush = on ? new SolidColorBrush(Accent) : Brushes.Transparent; Frame.Background = on ? new SolidColorBrush(Color.FromArgb(89, Accent.R, Accent.G, Accent.B)) : Brushes.Transparent;
            AutomationProperties.SetItemStatus(Frame, on ? "Selected" : "");
        }
        static Color Accent => Application.Current.TryFindResource("AccentFillColorDefaultBrush") is SolidColorBrush b ? b.Color : SystemColors.HighlightColor;
    }

    /// `picture` draws the previews of the invented windows, for the pictures of the app.
    public static FrameworkElement Build(Board b, Dictionary<nint, Tile> tiles, Func<nint, ImageSource?> small, Func<nint, ImageSource?> large, Action<nint> click, Func<Pane, FrameworkElement>? picture)
    {
        double w = b.Tile;
        FrameworkElement Tile(Pane p)
        {
            var big = Picture(w * 0.3); var stage = new Grid { Width = w, Height = w * 0.625, Children = { big } }; if (picture?.Invoke(p) is { } drawn) { big.Visibility = Visibility.Collapsed; stage.Children.Add(drawn); }
            var little = Picture(18); little.Margin = new Thickness(0, 0, 6, 0);
            var title = Ui.Text(p.Title, 13); title.TextWrapping = TextWrapping.NoWrap; title.TextTrimming = TextTrimming.CharacterEllipsis; title.MaxWidth = w - 24; title.VerticalAlignment = VerticalAlignment.Center;
            var caption = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 20, Margin = new Thickness(0, 6, 0, 0), Children = { little, title } };
            var frame = new Border { Child = new StackPanel { Children = { stage, caption } }, Padding = new Thickness(5), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent };
            AutomationProperties.SetName(frame, p.Title); frame.MouseLeftButtonUp += (_, _) => click(p.Window);
            var t = tiles[p.Window] = new() { Stage = stage, Frame = frame, Small = little, Large = big }; t.Icon(small(p.Window), large(p.Window)); return frame;
        }
        FrameworkElement Segment(Group g)
        {
            double wide = g.Panes.Count * (w + 2 * Board.Gap) - Board.Gap;
            var name = Ui.Text(g.Name ?? "Everything else", 14, bold: true, faint: g.Name == null); name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = wide - 7; name.HorizontalAlignment = HorizontalAlignment.Left; name.Margin = new Thickness(7, 0, 0, 0);
            return Ui.Column(6, name, Beside(g.Panes.Select(Tile)));
        }
        static StackPanel Beside(IEnumerable<FrameworkElement> all) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var e in all) { if (s.Children.Count > 0) e.Margin = new Thickness(Board.Gap, 0, 0, 0); s.Children.Add(e); } return s; }
        var rows = Ui.Column(Board.Gap, [.. b.Rows.Select(r => { var l = Beside(r.Select(Segment)); l.HorizontalAlignment = HorizontalAlignment.Center; return (UIElement)l; })]);
        return new Border { Child = rows, Padding = new Thickness(24, 20, 24, 20) };
    }
    static Image Picture(double size) { var i = new Image { Width = size, Height = size, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
}

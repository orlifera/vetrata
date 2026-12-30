using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Kit;

/// Draws a piece of the interface into a picture without showing it, for the README and for the tests.
public static class Shot
{
    public static RenderTargetBitmap Render(FrameworkElement e, double scale = 2)
    {
        e.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); e.Arrange(new Rect(e.DesiredSize)); e.UpdateLayout();
        var b = new RenderTargetBitmap(Math.Max(1, (int)(e.ActualWidth * scale)), Math.Max(1, (int)(e.ActualHeight * scale)), 96 * scale, 96 * scale, PixelFormats.Pbgra32); b.Render(e); return b;
    }
    /// The content on the plain colour that stands in for the glass, in the look of NAME_LOOK, then the app ends.
    public static void Save(UIElement content, double width, string path)
    {
        Application.Current.ThemeMode = Theme.Dark ? ThemeMode.Dark : ThemeMode.Light;
        // Controls find the colours of the theme through a window, so it needs one, far outside the screen.
        var box = new Border { Width = width, Padding = new Thickness(20), Background = new SolidColorBrush(Theme.Back), Child = content };
        var w = new Window { Content = box, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -32000, Top = -32000, SizeToContent = SizeToContent.WidthAndHeight }; w.Show();
        Host.Every(0.6, () =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Render(box))); using (var f = File.Create(path)) e.Save(f); Environment.Exit(0);
        });
    }
}

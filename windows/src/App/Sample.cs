using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Kit;
using Vetrata.Core;

namespace Vetrata;

/// Invented windows, the same as in the pictures of the Mac app.
static class Sample
{
    enum Look { Code, Page, Shell }
    static readonly (string Title, string Program, Look Look, double Hue)[] all =
    [
        ("index.html", "notepad.exe", Look.Code, 0.58), ("Fresh bread daily", "explorer.exe", Look.Page, 0.08), (@"C:\Code\bakery-site", @"System32\cmd.exe", Look.Shell, 0.35),
        ("Tide.cs", "notepad.exe", Look.Code, 0.85), ("tide-clock", @"System32\cmd.exe", Look.Shell, 0.5), ("Holiday plans", "explorer.exe", Look.Page, 0.3),
    ];
    public static FrameworkElement Board()
    {
        Pane P(int n) => new(n, all[n].Title);
        var b = new Board([new Group("bakery-site", [P(0), P(1), P(2)]), new Group("tide-clock", [P(3), P(4)]), new Group(null, [P(5)])], 900, 700); // small enough for the screen of GitHub's machine, or the picture is cut
        ImageSource? Icon(nint w) => Windows.File(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), all[w].Program));
        var tiles = new System.Collections.Generic.Dictionary<nint, BoardWindow.Tile>(); var v = BoardWindow.Build(b, tiles, Icon, Icon, _ => { }, p => Mock(all[p.Window].Look, all[p.Window].Hue)); tiles[1].Mark(true); return v;
    }
    static Color Hue(double h, double s, double v)
    {
        double C(double n) { var k = (n + h * 6) % 6; return v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)); }
        return Color.FromRgb((byte)(C(5) * 255), (byte)(C(3) * 255), (byte)(C(1) * 255));
    }
    /// A drawing of a window.
    static FrameworkElement Mock(Look look, double hue)
    {
        bool dark = look != Look.Page; var tint = Hue(hue, 0.55, dark ? 0.9 : 0.8); var ink = dark ? Colors.White : Colors.Black;
        static Color Clear(Color c, double a) => Color.FromArgb((byte)(a * 255), c.R, c.G, c.B);
        static Border Bar(double w, Color c, double h = 9) => new() { Width = w, Height = h, CornerRadius = new CornerRadius(h / 2), Background = new SolidColorBrush(c), HorizontalAlignment = HorizontalAlignment.Left };
        var lines = look switch
        {
            Look.Code => Enumerable.Range(0, 13).Select(i => { var l = Ui.Line(8, Bar(40 + i * 37 % 60, tint), Bar(70 + i * 53 % 130, Clear(ink, 0.35))); l.Margin = new Thickness(new[] { 0, 1, 1, 2, 2, 1, 0, 0, 1, 2, 2, 1, 0 }[i] * 24, 0, 0, 0); return (UIElement)l; }),
            Look.Shell => Enumerable.Range(0, 8).Select(i => (UIElement)Ui.Line(8, Bar(12, tint), Bar(60 + i * 71 % 190, Clear(ink, 0.4)))),
            _ => new UIElement[] { new Border { Height = 130, CornerRadius = new CornerRadius(10), Background = new LinearGradientBrush(tint, Clear(tint, 0.4), 45) }, Bar(230, Clear(ink, 0.65), 16) }.Concat(Enumerable.Range(0, 4).Select(i => (UIElement)Bar(380 - i * 47 % 120, Clear(ink, 0.22)))),
        };
        var buttons = Ui.Line(20, [.. new[] { "\uE921", "\uE922", "\uE8BB" }.Select(g => (UIElement)Ui.Glyph(g, 10, new SolidColorBrush(Clear(ink, 0.7))))]); buttons.HorizontalAlignment = HorizontalAlignment.Right; buttons.Margin = new Thickness(0, 12, 16, 12);
        var text = Ui.Column(13, [.. lines]); text.Margin = new Thickness(22, 0, 22, 0);
        var page = new StackPanel { Children = { buttons, text } };
        return new Viewbox { Child = new Border { Width = 520, Height = 325, Background = new SolidColorBrush(dark ? Hue(hue, 0.35, 0.14) : Color.FromRgb(247, 247, 247)), Child = page, ClipToBounds = true } };
    }
}

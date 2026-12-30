using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Kit;

/// The icon next to the clock. It is a symbol from Segoe Fluent Icons, white on a dark taskbar and black on a light one.
public sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon icon = new();
    readonly System.Windows.Threading.Dispatcher dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
    IntPtr handle; string glyph, text; bool faint;

    public Tray(string glyph, string text, Action click, Func<Forms.ContextMenuStrip>? menu = null, bool faint = false)
    {
        this.glyph = glyph; this.text = text; this.faint = faint; Draw(); icon.Visible = true;
        icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Right && menu != null)
            {
                var m = menu(); Native.SetForegroundWindow(Messages.Handle); m.Show(Forms.Cursor.Position); // in front, so that a click elsewhere closes it
            }
            else if (e.Button is Forms.MouseButtons.Left or Forms.MouseButtons.Right) click();
        };
        SystemEvents.UserPreferenceChanged += Look; Application.Current.Exit += (_, _) => Dispose();
    }
    void Look(object s, UserPreferenceChangedEventArgs e) => dispatcher.BeginInvoke(Draw);
    /// Faint is for an app that is switched off.
    public void Set(string glyph, string text, bool faint = false) { if (glyph == this.glyph && text == this.text && faint == this.faint) return; this.glyph = glyph; this.text = text; this.faint = faint; Draw(); }

    void Draw()
    {
        int size = Math.Max(16, Forms.SystemInformation.SmallIconSize.Width) * 2;
        // The shape itself, centred: drawn as text, symbols lose their top at this size.
        var shape = new FormattedText(glyph, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ui.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 100, Brushes.Black, 1).BuildGeometry(default);
        var r = shape.Bounds; var visual = new DrawingVisual();
        if (!r.IsEmpty) using (var c = visual.RenderOpen())
        {
            double k = Math.Min(size * 0.94 / Math.Max(r.Width, r.Height), size / 100.0);
            c.PushTransform(new MatrixTransform(k, 0, 0, k, size / 2.0 - k * (r.X + r.Width / 2), size / 2.0 - k * (r.Y + r.Height / 2)));
            c.DrawGeometry(new SolidColorBrush(Theme.DarkTaskbar ? Colors.White : Color.FromRgb(20, 20, 20)) { Opacity = faint ? 0.4 : 1 }, null, shape);
        }
        var png = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32); png.Render(visual);
        using var s = new System.IO.MemoryStream(); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(png)); e.Save(s); s.Position = 0;
        if (Host.CustomData is { } d) System.IO.File.WriteAllBytes(System.IO.Path.Combine(d, "tray.png"), s.ToArray()); // for the tests
        using var b = new Drawing.Bitmap(s); var old = handle; handle = b.GetHicon();
        icon.Icon = Drawing.Icon.FromHandle(handle); icon.Text = text.Length > 63 ? text[..63] : text; if (old != IntPtr.Zero) Native.DestroyIcon(old);
    }
    /// A message in the corner of the screen.
    public void Say(string title, string body) => icon.ShowBalloonTip(5000, title, body, Forms.ToolTipIcon.None);
    public void Dispose() { SystemEvents.UserPreferenceChanged -= Look; icon.Visible = false; icon.Dispose(); if (handle != IntPtr.Zero) Native.DestroyIcon(handle); handle = IntPtr.Zero; }
}

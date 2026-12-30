using System;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Kit;

/// A see-through window of one colour that clicks go through. WPF takes the "layered" style away from its own
/// windows, and without it they are opaque and catch clicks, so this one is a plain Windows form.
public sealed class Sheet : Forms.Form
{
    public Sheet(Native.RECT r, Drawing.Color color)
    {
        FormBorderStyle = Forms.FormBorderStyle.None; StartPosition = Forms.FormStartPosition.Manual; AutoScaleMode = Forms.AutoScaleMode.None; ShowInTaskbar = false; BackColor = color; Text = Host.Name;
        Bounds = new Drawing.Rectangle(r.Left, r.Top, r.Width, r.Height); _ = Handle; Alpha(0);
        Native.SetWindowPos(Handle, IntPtr.Zero, r.Left, r.Top, r.Width, r.Height, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }
    protected override Forms.CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= (int)(Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE); return p; }
    }
    protected override bool ShowWithoutActivation => true;
    /// From 0 to 1.
    public void Alpha(double a) => Native.SetLayeredWindowAttributes(Handle, 0, (byte)Math.Round(Math.Clamp(a, 0, 1) * 255), Native.LWA_ALPHA);
}

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Kit;

/// Short names for the pieces of an interface made in code. Controls take their look from WPF's Windows 11 theme.
public static class Ui
{
    public static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets"), Font = new("Segoe UI Variable Text, Segoe UI");

    public static StackPanel Column(double gap, params UIElement[] all) => Stack(Orientation.Vertical, gap, all);
    public static StackPanel Line(double gap, params UIElement[] all) => Stack(Orientation.Horizontal, gap, all);
    static StackPanel Stack(Orientation o, double gap, IReadOnlyList<UIElement> all)
    {
        var p = new StackPanel { Orientation = o };
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] is FrameworkElement f)
            {
                if (i > 0) f.Margin = o == Orientation.Vertical ? new Thickness(f.Margin.Left, f.Margin.Top + gap, f.Margin.Right, f.Margin.Bottom) : new Thickness(f.Margin.Left + gap, f.Margin.Top, f.Margin.Right, f.Margin.Bottom);
                if (o == Orientation.Horizontal) f.VerticalAlignment = VerticalAlignment.Center;
            }
            p.Children.Add(all[i]);
        }
        return p;
    }
    /// One thing at the left, others at the right.
    public static DockPanel Between(UIElement left, params UIElement[] right)
    {
        var p = new DockPanel { LastChildFill = true }; var r = Line(8, right); DockPanel.SetDock(r, Dock.Right); p.Children.Add(r);
        if (left is FrameworkElement f) f.VerticalAlignment = VerticalAlignment.Center;
        p.Children.Add(left); return p;
    }
    public static TextBlock Text(string s, double size = 14, bool bold = false, bool faint = false)
    {
        var t = new TextBlock { Text = s, FontSize = size, FontFamily = Font, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        t.SetResourceReference(TextBlock.ForegroundProperty, faint ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush"); return t;
    }
    /// A symbol by its code in Segoe Fluent Icons, such as "\uE706".
    public static TextBlock Glyph(string code, double size = 16, Brush? brush = null)
    {
        var t = new TextBlock { Text = code, FontFamily = Icons, FontSize = size, LineHeight = size, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, VerticalAlignment = VerticalAlignment.Center };
        if (brush != null) t.Foreground = brush; else t.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
        AutomationProperties.SetName(t, ""); return t;
    }
    public static Border Divider() { var b = new Border { Height = 1 }; b.SetResourceReference(Border.BackgroundProperty, "DividerStrokeColorDefaultBrush"); return b; }
    public static CheckBox Check(string s, bool on, Action<bool> set) { var c = new CheckBox { Content = Text(s), IsChecked = on, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 0, 0), MinWidth = 0 }; AutomationProperties.SetName(c, s); c.Checked += (_, _) => set(true); c.Unchecked += (_, _) => set(false); return c; }
    public static Button Button(string s, Action a, bool main = false)
    {
        var b = new Button { Content = s, Padding = new Thickness(12, 5, 12, 6) }; if (main) b.SetResourceReference(FrameworkElement.StyleProperty, "AccentButtonStyle"); b.Click += (_, _) => a(); return b;
    }
    /// A button that is only a symbol. The name is for its tooltip and for screen readers.
    public static Button IconButton(string glyph, string name, Action a)
    {
        var b = new Button { Content = Glyph(glyph, 14), Padding = new Thickness(7), ToolTip = name, Background = Brushes.Transparent, BorderThickness = new Thickness(0) }; AutomationProperties.SetName(b, name); b.Click += (_, _) => a(); return b;
    }
    public static StackPanel Slider(string title, double value, double from, double to, Func<double, string> show, Action<double> set)
    {
        var n = Text(show(value), 14, faint: true); var s = new Slider { Minimum = from, Maximum = to, Value = value, IsMoveToPointEnabled = true, LargeChange = (to - from) / 10, SmallChange = (to - from) / 100 };
        AutomationProperties.SetName(s, title); s.ValueChanged += (_, e) => { n.Text = show(e.NewValue); set(e.NewValue); }; return Column(2, Between(Text(title), n), s);
    }
    public static ComboBox Pick<T>(string name, IReadOnlyList<(T Value, string Label)> options, T value, Action<T> set) where T : notnull
    {
        var c = new ComboBox { MinWidth = 120 }; AutomationProperties.SetName(c, name); foreach (var o in options) c.Items.Add(new ComboBoxItem { Content = o.Label, Tag = o.Value, IsSelected = o.Value.Equals(value) });
        c.SelectionChanged += (_, _) => { if (c.SelectedItem is ComboBoxItem { Tag: T v }) set(v); }; return c;
    }
    public static string Percent(double v) => $"{Math.Round(v * 100)}%";
}

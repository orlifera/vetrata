using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Kit;
using Vetrata.Core;

namespace Vetrata;

static class Program
{
    static Store<AppState> store = null!;
    static Flyout panel = null!;

    [STAThread]
    static int Main() => Host.Run("Vetrata", Start, () => panel.Show());

    static void Start()
    {
        store = new(Host.DataFolder) { Problem = m => Host.Log("could not save: " + m) };
        if (Host.Env("SNAPSHOT") is { } path) { if (Host.Env("SWITCHER") != null) Shot.Save(Sample.Board(), double.NaN, path); else Shot.Save(Content(), 340, path); return; }
        new Switcher(store).Start(); panel = new Flyout(340, Content);
        var tray = new Tray(Panes, Tip, panel.Toggle, faint: !store.State.On); store.Changed += () => tray.Set(Panes, Tip, !store.State.On);
        if (Host.Env("PANEL") != null) panel.Show();
    }
    const string Panes = "\uE7C4";
    static string Tip => store.State.On ? "Vetrata, on" : "Vetrata, off";

    static UIElement Content()
    {
        static string Hint(bool on) => on ? "Hold Alt and press Tab." : "Alt+Tab works as usual.";
        var s = store.State; var hint = Ui.Text(Hint(s.On), faint: true);
        var on = Ui.Check("On", s.On, v => { store.Update(x => x with { On = v }); hint.Text = Hint(v); }); on.MinWidth = 0;
        var folders = Ui.Column(8, Ui.Text("Project folders", bold: true), Ui.Text("Every folder inside these is a project.", 13, faint: true));
        void Add(FrameworkElement e, double gap) { e.Margin = new Thickness(0, gap, 0, 0); folders.Children.Add(e); }
        foreach (var p in s.Parents)
        {
            var t = Ui.Text(p); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.ToolTip = p;
            Add(Ui.Between(t, Ui.IconButton("\uECC9", $"Remove {p}", () => { store.Update(x => x.Without(p)); panel.Rebuild(); })), 4);
        }
        var add = Ui.Button("Add folder…", Ask); add.HorizontalAlignment = HorizontalAlignment.Left; Add(add, 8);
        return Ui.Column(14,
            Ui.Between(Ui.Text("Vetrata", 20, bold: true), on), hint,
            Ui.Divider(), folders, Ui.Divider(),
            Ui.Check("Open when I sign in", Startup.On, v => Startup.On = v), Ui.Between(Ui.Text(""), Ui.Button("Quit", Host.Quit)));
    }
    static void Ask()
    {
        var d = new Microsoft.Win32.OpenFolderDialog { Title = "The folder where you keep your projects", Multiselect = true };
        if (d.ShowDialog() == true) store.Update(x => d.FolderNames.Aggregate(x, (y, f) => y.With(f)));
        panel.Show();
    }
}

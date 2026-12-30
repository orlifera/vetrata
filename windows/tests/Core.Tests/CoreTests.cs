using Vetrata.Core;
using Xunit;

public class CoreTests
{
    static Pane P(int n, string title, string? doc = null) => new(n, title, "App", doc);
    static readonly Project[] All = [new("shop-api", @"C:\d\shop-api"), new("shop", @"C:\d\shop"), new("go", @"C:\d\go")];

    [Fact] public void ProjectOfAWindow()
    {
        string? Of(string title, string? doc = null) => Projects.Of(P(1, title, doc), All)?.Name;
        Assert.Equal("shop", Of("x", @"C:\d\shop\a.cs")); Assert.Equal("shop-api", Of("x", @"C:\d\shop-api")); Assert.Equal("shop", Of("x", @"c:\D\Shop")); Assert.Equal("shop", Of("x", "C:\\d\\shop/a"));
        Assert.Null(Of("x", @"C:\d\shopping\a")); Assert.Equal("go", Of("about shop", @"C:\d\go\a"));
        Assert.Equal("shop-api", Of("main.ts - shop-api - Visual Studio Code")); Assert.Equal("shop", Of("me/Shop: issues")); Assert.Equal("shop", Of(@"C:\d\shop\a.txt - Notepad++"));
        Assert.Null(Of("workshop, shops")); Assert.Null(Of("go home")); // too short to trust in a title
        Assert.True(Projects.Names("shop", "workshop shop")); Assert.True(Projects.Names("caffe", "Caffè, menu")); Assert.False(Projects.Names("shop", "")); Assert.False(Projects.Names("shop", "shop_2"));
    }
    [Fact] public void FindsProjects()
    {
        var d = Temporary(); foreach (var n in new[] { "shop", "shop-api", ".git" }) Directory.CreateDirectory(Path.Combine(d, n)); File.WriteAllText(Path.Combine(d, "notes.txt"), "");
        Assert.Equal(["shop-api", "shop"], Projects.Find([d, "/nowhere", ""]).Select(p => p.Name)); Assert.Equal(Path.Combine(d, "shop"), Projects.Find([d])[1].Path);
    }
    [Fact] public void Groups()
    {
        var g = Projects.Sort([P(1, "mail"), P(2, "shop"), P(3, "shop-api"), P(4, "a", @"C:\d\shop\b")], All);
        Assert.Equal(["shop", "shop-api", null], g.Select(x => x.Name)); Assert.Equal([2, 4], g[0].Panes.Select(p => (int)p.Window)); Assert.Empty(Projects.Sort([], All));
    }
    [Fact] public void PlacesOnTheBoard()
    {
        Pane[] Some(int a, int b) => [.. Enumerable.Range(a, b - a + 1).Select(n => P(n, ""))];
        Group[] g = [new("a", Some(1, 3)), new("b", Some(4, 5)), new(null, Some(6, 12))];
        int[][] Shape(int columns) => [.. Board.Place(g, columns).Select(r => r.Select(s => s.Panes.Count).ToArray())];
        Assert.Equal([[3], [2], [4], [3]], Shape(4)); Assert.Equal([[3, 2], [5], [2]], Shape(5));
        foreach (var (w, h) in new[] { (1500.0, 900.0), (900, 500), (200, 200) }) Assert.Equal(Enumerable.Range(1, 12), new Board(g, w, h).Order.Select(p => (int)p.Window));
        Assert.True(new Board(g, 3000, 1500).Tile > new Board(g, 1300, 700).Tile);
        var b = new Board(Board.Place(g, 4));
        Assert.Equal(1, b.Moved(12, Move.Next)); Assert.Equal(12, b.Moved(1, Move.Previous)); Assert.Equal(5, b.Moved(3, Move.Down)); Assert.Equal(10, b.Moved(1, Move.Up)); Assert.Equal(1, b.Moved(99, Move.Next)); Assert.Null(new Board().Moved(null, Move.Down));
    }

    const int LAlt = 0xA4, LShift = 0xA0, LCtrl = 0xA2;
    static (KeyAction, bool) Down(Keys k, int key, bool alt = true, bool shift = false, bool other = false, bool down = false, long now = 1000) => k.Read(key, false, alt, shift, other, down, now);
    static (KeyAction, bool) Release(Keys k, int key, long now = 1000) => k.Read(key, true, false, false, false, true, now);
    static readonly (KeyAction, bool) Pass = (KeyAction.None, false), Kept = (KeyAction.None, true);
    static Keys Opened() { var k = new Keys(); Assert.Equal((KeyAction.Open, true), Down(k, Keys.Tab)); Assert.Equal(Kept, Release(k, Keys.Tab)); return k; }

    [Fact] public void KeysOfAClosedBoard()
    {
        Assert.Equal((KeyAction.OpenBack, true), Down(new(), Keys.Tab, shift: true)); Assert.Equal(Pass, Down(new(), Keys.Tab, alt: false)); Assert.Equal(Pass, Down(new(), Keys.Tab, other: true));
        var k = new Keys(); for (int c = 0; c < 256; c++) if (c != Keys.Tab) { Assert.Equal(Pass, Down(k, c)); Assert.Equal(Pass, Release(k, c)); Assert.False(k.Cares(c, false)); }
        Assert.Equal(Pass, Release(k, Keys.Tab)); Assert.Equal(Pass, Down(k, 999)); Assert.False(k.Open);
    }
    [Fact] public void KeysOfAnOpenBoard()
    {
        var k = Opened(); Assert.True(k.Open);
        foreach (var (key, a) in new[] { (Keys.Tab, KeyAction.Next), (Keys.Right, KeyAction.Next), (Keys.Left, KeyAction.Previous), (Keys.Up, KeyAction.Up), (Keys.Down, KeyAction.Down), (0x51, KeyAction.None) }) { Assert.Equal((a, true), Down(k, key)); Assert.Equal(Kept, Release(k, key)); }
        Assert.Equal((KeyAction.Previous, true), Down(k, Keys.Tab, shift: true)); Assert.Equal(Kept, Release(k, Keys.Tab));
        Assert.Equal(Pass, Down(k, LAlt)); // a held Alt repeats
        Assert.Equal((KeyAction.Choose, false), Release(k, LAlt)); Assert.False(k.Open); Assert.Equal(Pass, Release(k, LAlt));
    }
    [Fact] public void ShiftDoesNotGetStuck()
    {
        // Pressed before the board opened: Windows has it as held, so its release goes through.
        var k = Opened(); Assert.Equal(Pass, Down(k, LShift, down: true)); Assert.Equal(Pass, Release(k, LShift));
        // Pressed while it is open: nobody else hears of it, but it counts.
        Assert.Equal(Kept, Down(k, LShift)); Assert.Equal((KeyAction.Previous, true), Down(k, Keys.Tab)); Assert.Equal(Kept, Release(k, Keys.Tab)); Assert.Equal(Kept, Release(k, LShift)); Assert.Equal((KeyAction.Next, true), Down(k, Keys.Tab));
        // A letter held since before: no repeats, but the release goes through.
        k = Opened(); Assert.Equal(Kept, Down(k, 0x57, down: true)); Assert.Equal(Pass, Release(k, 0x57));
    }
    [Fact] public void KeysThatCloseTheBoard()
    {
        foreach (var (key, a) in new[] { (Keys.Escape, KeyAction.Cancel), (Keys.Return, KeyAction.Choose) })
        {
            var k = Opened(); Assert.Equal((a, true), Down(k, key)); Assert.False(k.Open);
            Assert.Equal(Kept, Down(k, key, now: 1500)); Assert.Equal(Kept, Down(k, key, now: 1530)); Assert.Equal(Kept, Release(k, key)); // held on: not for the window in front
            Assert.Equal(Pass, Release(k, LAlt)); Assert.Equal(Pass, Down(k, key, alt: false));
        }
        var again = Opened(); Down(again, Keys.Escape); Release(again, Keys.Escape); Assert.Equal((KeyAction.Open, true), Down(again, Keys.Tab)); // Alt is still held
        var held = new Keys(); Down(held, Keys.Tab); Release(held, LAlt); Assert.Equal(Kept, Down(held, Keys.Tab, alt: false, now: 1400)); Assert.Equal(Kept, Release(held, Keys.Tab)); // Alt let go before Tab
    }
    [Fact] public void MissedReleases()
    {
        var k = Opened(); Assert.Equal((KeyAction.Choose, false), Down(k, 0x41, alt: false)); Assert.False(k.Open); Assert.Equal(Pass, Release(k, 0x41)); // Alt went up unseen, and the letter is for the program
        k = new Keys(); Down(k, Keys.Tab); k.Open = false; Assert.Equal((KeyAction.Open, true), Down(k, Keys.Tab, now: 9000)); // Tab went up unseen
    }
    [Fact] public void NothingStaysHeldWhateverIsPressed()
    {
        // Random typing: a release is kept exactly when Windows never saw the press, and Alt is never kept.
        var r = new Random(7); int[] some = [Keys.Tab, Keys.Tab, Keys.Escape, Keys.Return, Keys.Left, LAlt, LAlt, LShift, LCtrl, 0x41];
        var k = new Keys(); var pressed = new HashSet<int>(); var windows = new HashSet<int>(); long now = 1;
        for (int i = 0; i < 200_000; i++)
        {
            int key = some[r.Next(some.Length)]; bool up = pressed.Contains(key) && r.Next(3) > 0; now += r.Next(1, 90);
            var (_, keep) = k.Read(key, up, windows.Contains(LAlt), windows.Contains(LShift), windows.Contains(LCtrl), windows.Contains(key), now);
            if (key == LAlt) Assert.False(keep);
            if (up) { pressed.Remove(key); if (!keep) windows.Remove(key); } else { pressed.Add(key); if (!keep) windows.Add(key); }
            Assert.Subset(pressed, windows);
        }
    }

    static readonly WindowFacts Plain = new(true, false, 0, true, "Notepad", "a.txt - Notepad", 600, 400, false);
    [Fact] public void WhichWindowsAreListed()
    {
        Assert.True(Plain.Listed); Assert.False((Plain with { Visible = false }).Listed); Assert.False((Plain with { Cloaked = true }).Listed); Assert.False((Plain with { Title = "" }).Listed);
        Assert.False((Plain with { ExStyle = 0x80 }).Listed); Assert.False((Plain with { ExStyle = 0x8000000 }).Listed); Assert.False((Plain with { Main = false }).Listed);
        Assert.True((Plain with { ExStyle = 0x40080 }).Listed); Assert.True((Plain with { Main = false, ExStyle = 0x40000 }).Listed); // a window can ask to be listed
        Assert.False((Plain with { Width = 0, Height = 0 }).Listed); Assert.True((Plain with { Width = 0, Height = 0, Minimised = true }).Listed);
        Assert.False((Plain with { Class = "Progman", Title = "Program Manager" }).Listed); Assert.True((Plain with { Class = "ApplicationFrameWindow" }).Listed);
    }
    [Fact] public void LastUsedFirst()
    {
        var r = new Recent(); Pane[] screen = [P(9, "always on top"), P(1, ""), P(2, ""), P(3, "")]; int[] Sorted(params Pane[] p) => [.. r.Sort(p).Select(x => (int)x.Window)];
        Assert.Equal([9, 1, 2, 3], Sorted(screen)); r.Used(2); r.Used(1); r.Used(0); Assert.Equal([1, 2, 9, 3], Sorted(screen));
        Assert.Equal([2, 9, 3, 1], Sorted(P(9, ""), P(1, "") with { Minimised = true }, P(2, ""), P(3, ""))); r.Left(1); Assert.Equal([2, 9, 1, 3], Sorted(screen));
        for (int i = 10; i < 900; i++) r.Used(i); Assert.Equal([9, 1, 2, 3], Sorted(screen)); // forgotten
        Assert.Equal(1, Recent.Start([P(9, ""), P(1, "")], 9)); Assert.Equal(9, Recent.Start([P(9, ""), P(1, "")], 5)); Assert.Equal(9, Recent.Start([P(9, "")], 9));
    }

    static string Temporary() => Directory.CreateTempSubdirectory().FullName;
    [Fact] public void SettingsAreKept()
    {
        var d = Temporary(); int told = 0; var s = new Store<AppState>(d); s.Changed += () => told++;
        s.Update(x => x.With(@"C:\a")); s.Update(x => x.With(@"c:\A")); Assert.Equal(1, told); Assert.Equal([@"C:\a"], new Store<AppState>(d).State.Parents); Assert.True(new Store<AppState>(d).State.On);
        s.Update(x => x.With(@"C:\b").Without(@"C:\A")); Assert.Equal([@"C:\b"], s.State.Parents);
        File.WriteAllText(Path.Combine(d, "state.json"), """{"parents":["C:\\a"]}"""); Assert.True(new Store<AppState>(d).State.On); Assert.Single(new Store<AppState>(d).State.Parents);
        File.WriteAllText(Path.Combine(d, "state.json"), "{}"); Assert.True(new Store<AppState>(d).State.On); Assert.Empty(new Store<AppState>(d).State.Parents);
    }
    [Fact] public void ADamagedFileIsKept()
    {
        var d = Temporary(); var f = Path.Combine(d, "state.json"); File.WriteAllText(f, "oops"); var s = new Store<AppState>(d);
        Assert.True(s.State.On); s.Update(x => x with { On = false }); Assert.Equal("oops", File.ReadAllText(f + ".damaged")); Assert.False(new Store<AppState>(d).State.On);
    }
}

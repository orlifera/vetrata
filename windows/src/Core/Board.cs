namespace Vetrata.Core;

public enum Move { Next, Previous, Up, Down }

/// Places the groups in rows, with previews as large as the screen allows. Sizes are in WPF units.
public sealed class Board
{
    public const double Gap = 14, Header = 30, Caption = 34;
    public IReadOnlyList<IReadOnlyList<Group>> Rows { get; private set; } = [];
    public double Tile { get; private set; } = 280;
    public Board() { }
    public Board(IReadOnlyList<IReadOnlyList<Group>> rows) => Rows = rows;
    public Board(IReadOnlyList<Group> groups, double width, double height)
    {
        foreach (var t in new double[] { 320, 280, 240, 200, 160, 130 })
        {
            Tile = t; Rows = Place(groups, Math.Max(1, (int)((width - Gap) / (t + 2 * Gap))));
            if (Rows.Count * RowHeight(t) <= height) return;
        }
    }
    public static double RowHeight(double t) => t * 0.625 + Caption + Header + 3 * Gap;

    public static List<List<Group>> Place(IReadOnlyList<Group> groups, int columns)
    {
        var rows = new List<List<Group>>(); int used = 0;
        foreach (var g in groups)
        {
            if (rows.Count == 0 || used + g.Panes.Count > columns) { rows.Add([]); used = 0; }
            for (int i = 0; i < g.Panes.Count;)
            {
                if (used == columns) { rows.Add([]); used = 0; }
                int n = Math.Min(columns - used, g.Panes.Count - i); rows[^1].Add(new(g.Name, [.. g.Panes.Skip(i).Take(n)])); used += n; i += n;
            }
        }
        return rows;
    }
    public List<Pane> Order => [.. Rows.SelectMany(r => r).SelectMany(g => g.Panes)];

    public nint? Moved(nint? from, Move m)
    {
        var all = Order; if (all.Count == 0) return null;
        int i = all.FindIndex(p => p.Window == from); if (i < 0) return all[0].Window;
        if (m == Move.Next) return all[(i + 1) % all.Count].Window;
        if (m == Move.Previous) return all[(i + all.Count - 1) % all.Count].Window;
        var lines = Rows.Select(r => r.SelectMany(g => g.Panes).ToList()).ToList();
        int row = lines.FindIndex(l => l.Any(p => p.Window == from)), column = lines[row].FindIndex(p => p.Window == from);
        var to = lines[(row + (m == Move.Down ? 1 : lines.Count - 1)) % lines.Count]; return to[Math.Min(column, to.Count - 1)].Window;
    }
}

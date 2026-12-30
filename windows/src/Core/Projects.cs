using System.Globalization;

namespace Vetrata.Core;

/// A window. Document is the folder it shows, where Windows can tell.
public sealed record Pane(nint Window, string Title, string App = "", string? Document = null, bool Minimised = false);
public sealed record Project(string Name, string Path);
public sealed record Group(string? Name, IReadOnlyList<Pane> Panes);

public static class Projects
{
    public static List<Project> Find(IEnumerable<string> parents)
    {
        var all = new List<Project>();
        foreach (var p in parents)
        {
            try
            {
                foreach (var d in new DirectoryInfo(p).EnumerateDirectories())
                    if (!d.Name.StartsWith('.') && (d.Attributes & FileAttributes.Hidden) == 0) all.Add(new(d.Name, d.FullName));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException) { }
        }
        // The longest name first, so "shop-api" wins over "shop".
        return [.. all.OrderByDescending(p => p.Name.Length).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)];
    }
    /// The folder of the window decides. Without one, the project's name as a word of its own in the title.
    public static Project? Of(Pane p, IReadOnlyList<Project> all)
    {
        if (p.Document is { } d && all.FirstOrDefault(x => Inside(d, x.Path)) is { } hit) return hit;
        return all.FirstOrDefault(x => x.Name.Length > 2 && Names(x.Name, p.Title));
    }
    static bool Inside(string file, string folder) =>
        file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && (file.Length == folder.Length || file[folder.Length] is '\\' or '/');

    public static bool Names(string word, string text)
    {
        var c = CultureInfo.InvariantCulture.CompareInfo; const CompareOptions loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        static bool Part(char x) => char.IsLetterOrDigit(x) || x is '-' or '_';
        for (int from = 0; from < text.Length; from++)
        {
            int at = c.IndexOf(text.AsSpan(from), word, loose, out int length); if (at < 0 || length == 0) return false;
            at += from; if ((at == 0 || !Part(text[at - 1])) && (at + length == text.Length || !Part(text[at + length]))) return true;
            from = at;
        }
        return false;
    }
    /// `panes` come with the last used first. Projects keep that order; windows without a project come last.
    public static List<Group> Sort(IEnumerable<Pane> panes, IReadOnlyList<Project> all)
    {
        var names = new List<string>(); var found = new Dictionary<string, List<Pane>>(StringComparer.OrdinalIgnoreCase); var rest = new List<Pane>();
        foreach (var p in panes)
        {
            if (Of(p, all)?.Name is not { } n) { rest.Add(p); continue; }
            if (!found.TryGetValue(n, out var l)) { found[n] = l = []; names.Add(n); }
            l.Add(p);
        }
        var groups = names.Select(n => new Group(n, found[n])).ToList(); if (rest.Count > 0) groups.Add(new(null, rest)); return groups;
    }
}

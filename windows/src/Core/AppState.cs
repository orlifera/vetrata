namespace Vetrata.Core;

/// What the app remembers.
public sealed record AppState
{
    public bool On { get; init; } = true;
    /// Folders whose subfolders are projects, such as C:\Code.
    public string[] Parents { get; init; } = [];
    public AppState With(string folder) => Parents.Contains(folder, StringComparer.OrdinalIgnoreCase) ? this : this with { Parents = [.. Parents, folder] };
    public AppState Without(string folder) => this with { Parents = [.. Parents.Where(p => !p.Equals(folder, StringComparison.OrdinalIgnoreCase))] };
}

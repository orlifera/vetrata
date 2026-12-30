using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vetrata.Core;

/// Everything the app remembers: one JSON file in its own data folder. T is a record with a default for every
/// property, so files from any version load. Lists and dictionaries in T must be replaced, not changed in place.
public sealed class Store<T> where T : class, new()
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };
    public T State { get; private set; }
    public string Folder { get; }
    public event Action? Changed;
    /// Told when a save fails.
    public Action<string> Problem = _ => { };
    string File => Path.Combine(Folder, "state.json");

    public Store(string folder) { Folder = folder; State = Read(File) ?? new T(); }

    static T? Read(string file)
    {
        string text;
        try { text = System.IO.File.ReadAllText(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        try { if (JsonSerializer.Deserialize<T>(text, Json) is { } s) return s; } catch (JsonException) { }
        try { System.IO.File.Copy(file, file + ".damaged", true); } catch (IOException) { }
        return null;
    }
    /// Update(s => s with { On = false }) saves and tells everyone, unless nothing changed.
    public void Update(Func<T, T> change)
    {
        var next = change(State); if (Text(next) == Text(State)) return;
        State = next; Save(); Changed?.Invoke();
    }
    static string Text(T s) => JsonSerializer.Serialize(s, Json);
    void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder); var temporary = File + ".new";
            System.IO.File.WriteAllText(temporary, Text(State)); System.IO.File.Move(temporary, File, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Problem(e.Message); }
    }
}

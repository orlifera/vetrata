using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace Kit;

/// Starts the app: one copy at a time, a log file, and a second launch that shows the first one.
/// NAME_DATA=folder runs against another folder and next to an installed copy, for tests.
public static class Host
{
    public static string Name { get; private set; } = "";
    public static string? CustomData { get; private set; }
    public static string DataFolder { get; private set; } = "";
    public static string Version => typeof(Host).Assembly.GetName().Version?.ToString(3) ?? "?";
    static readonly object gate = new();
    static Mutex? only;

    public static string? Env(string key) => Environment.GetEnvironmentVariable($"{Name.ToUpperInvariant()}_{key}") is { Length: > 0 } v ? v : null;

    public static int Run(string name, Action start, Action? reopen = null)
    {
        Name = name; CustomData = Env("DATA");
        if (CustomData != null) CustomData = Path.GetFullPath(CustomData);
        // Windows looks for programs in the current folder too, which may be Downloads.
        Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        DataFolder = CustomData ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
        Directory.CreateDirectory(DataFolder);
        if (CustomData == null)
        {
            only = new Mutex(true, $@"Local\{name}.app", out bool first);
            using var show = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}.show");
            if (!first) { Native.AllowSetForegroundWindow(uint.MaxValue); show.Set(); return 0; }
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown, ThemeMode = ThemeMode.System };
        app.DispatcherUnhandledException += (_, e) => { Log($"unhandled: {e.Exception}"); e.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"fatal: {e.ExceptionObject}");
        app.Startup += (_, _) =>
        {
            Log($"{name} {Version} started"); start();
            if (CustomData == null && reopen != null)
            {
                var show = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}.show");
                ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.BeginInvoke(reopen), null, Timeout.Infinite, false);
            }
        };
        app.Run(); Log("quit"); return 0;
    }
    public static void Quit() => Application.Current.Shutdown();

    public static void Log(string line)
    {
        try
        {
            lock (gate)
            {
                var file = Path.Combine(DataFolder, "log.txt");
                if (File.Exists(file) && new FileInfo(file).Length > 500_000) File.Delete(file);
                File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {line}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
    }
    /// Shows a file in Explorer.
    public static void Reveal(string file) => System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{file}\"")?.Dispose();
    /// Repeats on the interface thread for as long as the returned timer is on.
    public static System.Windows.Threading.DispatcherTimer Every(double seconds, Action work)
    {
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) }; t.Tick += (_, _) => work(); t.Start(); return t;
    }
}

using Microsoft.UI.Xaml;

namespace ChineseLearningApp;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        UnhandledException += (sender, e) =>
        {
            Diagnostics.Log(e.Exception, "unhandled");
        };
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _window = new MainWindow();
            _window.Activate();
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "launch");
            throw;
        }
    }
}

internal static class Diagnostics
{
    private const int MaxCrashLogs = 10;
    private static readonly string Folder = System.IO.Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
        "ChineseLearningApp", "crashes");

    public static void Log(Exception ex, string stage)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Folder);
            var file = System.IO.Path.Combine(Folder,
                "error-" + System.Guid.NewGuid().ToString("N") + ".txt");
            using (var stream = new System.IO.FileStream(
                file, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None))
            using (var writer = new System.IO.StreamWriter(stream))
            {
                writer.Write($"[{stage}] {ex}");
            }
            PruneLogs();
        }
        catch
        {
            // Logging must never mask the original failure.
        }
    }

    private static void PruneLogs()
    {
        try
        {
            var old = System.IO.Directory.GetFiles(Folder, "error-*.txt")
                .Select(f => new System.IO.FileInfo(f))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Skip(MaxCrashLogs);
            foreach (var file in old)
            {
                try { file.Delete(); } catch { /* keep pruning the rest */ }
            }
        }
        catch
        {
            // Retention is best effort.
        }
    }
}

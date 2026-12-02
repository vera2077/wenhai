using System.Text;
using System.Text.Json;

namespace ChineseLearningApp.Services;

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public double Rate { get; set; } = 1.0;
    public bool ShowPinyin { get; set; } = true;
    public int WindowWidth { get; set; } = 1100;
    public int WindowHeight { get; set; } = 720;
}

/// <summary>Stores small preferences as JSON in local app data.</summary>
public sealed class SettingsService
{
    private const long MaxFileBytes = 64L * 1024;
    private const int MaxDepth = 16;
    private static readonly JsonSerializerOptions Options =
        new() { PropertyNameCaseInsensitive = true, MaxDepth = MaxDepth };
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChineseLearningApp", "settings.json");

    /// <summary>Set when the latest save failed; empty when normal.</summary>
    public string SaveIssue { get; private set; } = "";

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new AppSettings();

            // One bounded read (cap + 1 bytes): a raced or oversized file can
            // never be fully materialized after a separate length check.
            var buffer = new byte[MaxFileBytes + 1];
            int total = 0;
            using (var stream = new FileStream(
                _path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: false))
            {
                while (total < buffer.Length)
                {
                    var read = stream.Read(buffer.AsSpan(total, buffer.Length - total));
                    if (read == 0) break;
                    total += read;
                }
            }
            if (total > MaxFileBytes) return new AppSettings();
            var json = Encoding.UTF8.GetString(buffer, 0, total);

            var settings = JsonSerializer.Deserialize<AppSettings>(json, Options);
            // Version 1 is the only accepted schema; older (< 1) and newer files are rejected.
            if (settings == null || settings.Version != 1) return new AppSettings();
            if (settings.Rate is not (0.75 or 1.0)) settings.Rate = 1.0;
            if (settings.WindowWidth < 600 || settings.WindowHeight < 400
                || settings.WindowWidth > 3840 || settings.WindowHeight > 2160)
            {
                settings.WindowWidth = 1100;
                settings.WindowHeight = 720;
            }
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        SaveIssue = "";
        string? tmp = null;
        try
        {
            var folder = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(folder);
            settings.Version = 1;
            tmp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Options));
            File.Move(tmp, _path, true);
            tmp = null;
        }
        catch (Exception)
        {
            // Preferences are non-critical; never crash the app over them.
            SaveIssue = "Your preferences could not be saved right now. Please try again later.";
            if (tmp != null)
            {
                try { File.Delete(tmp); } catch { /* best effort */ }
            }
        }
    }
}

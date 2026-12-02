using System.Text;
using System.Text.Json;
using ChineseLearningApp.Models;

namespace ChineseLearningApp.Services;

public sealed class ProgressService
{
    private const int CurrentVersion = 1;
    private const long MaxFileBytes = 8L * 1024 * 1024;
    private const int MaxDepth = 32;
    private const int MaxBackups = 10;
    private static readonly JsonSerializerOptions Options =
        new() { WriteIndented = true, MaxDepth = MaxDepth };
    private readonly string _folder;
    private readonly string _path;

    public ProgressData Data { get; private set; } = new();

    /// <summary>Set when an unreadable or future-version file was recovered; empty when normal.</summary>
    public string LoadIssue { get; private set; } = "";

    /// <summary>Set when the latest save failed; empty when normal.</summary>
    public string SaveIssue { get; private set; } = "";

    public ProgressService()
    {
        _folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChineseLearningApp");
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, "progress.json");
    }

    public void Load()
    {
        LoadIssue = "";
        if (!File.Exists(_path))
        {
            Data = new ProgressData { Version = CurrentVersion };
            return;
        }

        string json;
        try
        {
            // One bounded read: never check the length and then read the whole
            // file (TOCTOU). We buffer at most MaxFileBytes + 1; anything
            // larger is rejected without ever being materialized.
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
            if (total > MaxFileBytes)
            {
                var keptOversize = Backup("oversize");
                Data = new ProgressData { Version = CurrentVersion };
                LoadIssue = RecoveryNotice("Your saved progress is too large to read.", keptOversize);
                return;
            }
            json = Encoding.UTF8.GetString(buffer, 0, total);
        }
        catch (IOException)
        {
            // Transient IO must not be mistaken for corruption: keep in-memory data.
            LoadIssue = "Your saved progress could not be accessed right now; showing the current record.";
            return;
        }
        catch (UnauthorizedAccessException)
        {
            LoadIssue = "Your saved progress could not be accessed right now; showing the current record.";
            return;
        }
        catch (OutOfMemoryException)
        {
            LoadIssue = "Your saved progress is too large to read; showing the current record.";
            return;
        }

        ProgressData? loaded;
        try
        {
            loaded = JsonSerializer.Deserialize<ProgressData>(json, Options);
        }
        catch (JsonException)
        {
            var keptCorrupt = Backup("corrupt");
            Data = new ProgressData { Version = CurrentVersion };
            LoadIssue = RecoveryNotice("Your saved progress could not be read.", keptCorrupt);
            return;
        }
        catch (OutOfMemoryException)
        {
            LoadIssue = "Your saved progress is too large to read. Showing the current record.";
            return;
        }

        if (loaded is null)
        {
            var keptCorrupt = Backup("corrupt");
            Data = new ProgressData { Version = CurrentVersion };
            LoadIssue = RecoveryNotice("Your saved progress could not be read.", keptCorrupt);
            return;
        }

        if (loaded.Version < 1 || loaded.Version > CurrentVersion)
        {
            var keptVersion = Backup(loaded.Version > CurrentVersion ? "future" : "corrupt");
            Data = new ProgressData { Version = CurrentVersion };
            LoadIssue = RecoveryNotice("Your saved progress came from an unsupported version of the app.", keptVersion);
            return;
        }

        loaded.Version = CurrentVersion;
        loaded.Items ??= new();
        loaded.Events ??= new();
        // A hand-edited or corrupt file can contain null elements; drop them
        // before any consumer dereferences them.
        loaded.Events.RemoveAll(e => e is null);
        foreach (var key in loaded.Items.Keys.ToList())
        {
            var item = loaded.Items[key] ??= new ItemProgress();
            item.Skills ??= new();
            foreach (var skillKey in item.Skills.Keys.ToList())
            {
                var score = item.Skills[skillKey] ??= new SkillScore();
                score.Confidence = Math.Clamp(score.Confidence, 0, 4);
                score.IntervalDays = Math.Clamp(score.IntervalDays, 0, ReviewService.MaxIntervalDays);
                score.Repetitions = Math.Clamp(score.Repetitions, 0, ReviewService.MaxRepetitions);
            }
        }
        Data = loaded;
    }

    public void Save()
    {
        SaveIssue = "";
        string? tmp = null;
        try
        {
            Data.Version = CurrentVersion;
            tmp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Options));
            File.Move(tmp, _path, true);
            tmp = null;
        }
        catch (Exception)
        {
            // A locked progress file must not crash the app, but report it.
            SaveIssue = "Your progress could not be saved right now. Please try again later.";
            if (tmp != null)
            {
                try { File.Delete(tmp); } catch { /* best effort */ }
            }
        }
    }

    private bool Backup(string tag)
    {
        var kept = false;
        try
        {
            // GUID suffix + no-overwrite: a predictable name can never clobber
            // an earlier recovery copy.
            var name = $"progress.{tag}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json";
            File.Copy(_path, Path.Combine(_folder, name), overwrite: false);
            kept = true;
        }
        catch
        {
            // Best effort only: recovery must still work if the copy fails.
        }
        PruneBackups();
        return kept;
    }

    private static string RecoveryNotice(string reason, bool kept)
        => reason + (kept ? " A copy was kept and a fresh record was started."
                          : " A fresh record was started, but no backup copy could be kept.");

    private void PruneBackups()
    {
        try
        {
            var old = Directory.GetFiles(_folder, "progress.*.json")
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Skip(MaxBackups);
            foreach (var file in old)
            {
                try { file.Delete(); } catch { /* keep the rest */ }
            }
        }
        catch
        {
            // Retention is best effort.
        }
    }

    /// <summary>Read-only lookup; does not create an entry.</summary>
    public bool TryGetItem(string key, out ItemProgress? item)
        => Data.Items.TryGetValue(key, out item);

    /// <summary>Drops progress and events for keys no longer present in the content.</summary>
    public void Prune(IEnumerable<string> validKeys)
    {
        var valid = new HashSet<string>(validKeys, StringComparer.Ordinal);
        // Safety net: an empty key set (e.g. a failed content load) must never
        // be allowed to wipe every recorded item and overwrite progress.json.
        if (valid.Count == 0) return;

        var changed = false;
        foreach (var key in Data.Items.Keys.ToList())
        {
            if (valid.Contains(key)) continue;
            Data.Items.Remove(key);
            changed = true;
        }
        var eventsBefore = Data.Events.Count;
        Data.Events.RemoveAll(e => e == null || !valid.Contains(e.ItemKey));
        changed |= Data.Events.Count != eventsBefore;
        if (changed) Save();
    }

    /// <summary>Clears all recorded progress, keeping a backup of the old file.</summary>
    public void Reset()
    {
        Backup("reset");
        Data = new ProgressData { Version = CurrentVersion };
        LoadIssue = "";
        Save();
    }

    public ItemProgress Item(string key)
    {
        if (!Data.Items.TryGetValue(key, out var item))
        {
            item = new ItemProgress();
            Data.Items[key] = item;
        }
        return item;
    }

    public void Introduce(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            var item = Item(key);
            if (item.IntroducedAt != null) continue;
            item.IntroducedAt = DateTimeOffset.UtcNow;
            Data.Events.Add(new ProgressEvent { At = DateTimeOffset.UtcNow, ItemKey = key, Kind = "introduced" });
        }
        Save();
    }

    public void RecordEvent(string key, string kind, bool correct)
    {
        Data.Events.Add(new ProgressEvent { At = DateTimeOffset.UtcNow, ItemKey = key, Kind = kind, Correct = correct });
        if (Data.Events.Count > 200)
            Data.Events = Data.Events.Skip(Data.Events.Count - 200).ToList();
    }
}

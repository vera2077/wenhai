using System.Collections.ObjectModel;
using System.Text;
using System.Text.Json;

namespace ChineseLearningApp.Services;

public sealed class SavedWord
{
    public string Key { get; set; } = "";
    public string Hanzi { get; set; } = "";
    public string Pinyin { get; set; } = "";
    public string Meaning { get; set; } = "";
}

/// <summary>Personal, offline word notebook. No streaks, counts or obligations.</summary>
public sealed class SavedWordsService
{
    private const int Version = 1;
    private const long MaxFileBytes = 1_000_000;
    private const int MaxDepth = 16;
    private static readonly JsonSerializerOptions Options =
        new() { PropertyNameCaseInsensitive = true, MaxDepth = MaxDepth };
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChineseLearningApp");
    private static readonly string Path_ = Path.Combine(Folder, "saved-words.json");

    public ObservableCollection<SavedWord> Words { get; } = new();
    public string SaveIssue { get; private set; } = "";
    public int Count => Words.Count;

    public void Load()
    {
        Words.Clear();
        SaveIssue = "";
        try
        {
            if (!File.Exists(Path_)) return;
            // One bounded read (cap + 1 bytes): never check a length and then
            // read the whole file (TOCTOU) or materialize an oversized file.
            var buffer = new byte[MaxFileBytes + 1];
            int total = 0;
            using (var stream = new FileStream(
                Path_, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: false))
            {
                while (total < buffer.Length)
                {
                    var read = stream.Read(buffer.AsSpan(total, buffer.Length - total));
                    if (read == 0) break;
                    total += read;
                }
            }
            if (total > MaxFileBytes) { SaveIssue = "Saved words file is too large; nothing was changed."; return; }
            var data = JsonSerializer.Deserialize<SavedWordsData>(
                Encoding.UTF8.GetString(buffer, 0, total), Options);
            if (data?.Version != Version) { SaveIssue = "Saved words could not be read; a fresh notebook was started."; return; }
            foreach (var item in data.Words ?? new List<SavedWord>())
                if (!string.IsNullOrWhiteSpace(item.Key)) Words.Add(item);
        }
        catch (Exception)
        {
            SaveIssue = "Saved words could not be read; a fresh notebook was started.";
        }
    }

    public bool IsSaved(string key) => Words.Any(w => w.Key == key);

    public void Toggle(string key, string hanzi, string pinyin, string meaning)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        var existing = Words.FirstOrDefault(w => w.Key == key);
        if (existing is not null) Words.Remove(existing);
        else Words.Insert(0, new SavedWord { Key = key, Hanzi = hanzi, Pinyin = pinyin, Meaning = meaning });
        Save();
    }

    public void Remove(string key)
    {
        var existing = Words.FirstOrDefault(w => w.Key == key);
        if (existing is null) return;
        Words.Remove(existing);
        Save();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var tmp = Path.Combine(Folder, $"saved-words.{Guid.NewGuid():N}.tmp");
            var payload = new SavedWordsData { Version = Version, Words = Words.ToList() };
            File.WriteAllText(tmp, JsonSerializer.Serialize(payload,
                new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            File.Move(tmp, Path_, true);
            SaveIssue = "";
        }
        catch (Exception)
        {
            SaveIssue = "Saved words could not be written to this device.";
        }
    }

    private sealed class SavedWordsData
    {
        public int Version { get; set; }
        public List<SavedWord> Words { get; set; } = new();
    }
}

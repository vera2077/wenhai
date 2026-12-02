using System.Text;
using System.Text.Json;
using ChineseLearningApp.Models;

namespace ChineseLearningApp.Services;

public sealed class ContentService
{
    private const int MaxContentBytes = 32 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options =
        new() { PropertyNameCaseInsensitive = true, MaxDepth = 32 };

    public Curriculum Curriculum { get; private set; } = new();
    public Dictionary<string, VocabItem> VocabByKey { get; } = new();

    /// <summary>Set when the content file could not be loaded; empty when normal.</summary>
    public string LoadIssue { get; private set; } = "";

    public async Task LoadAsync()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Content", "content.json");
        try
        {
            if (!File.Exists(path))
            {
                Fail("Lesson content is missing.");
                return;
            }

            // Single bounded read: never check the length and then read the
            // whole file (TOCTOU). We buffer at most MaxContentBytes + 1;
            // anything larger is rejected without ever being materialized.
            var buffer = new byte[MaxContentBytes + 1];
            int total = 0;
            using (var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            {
                while (total < buffer.Length)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total));
                    if (read == 0) break;
                    total += read;
                }
            }
            if (total > MaxContentBytes)
            {
                Fail("Lesson content is too large to load.");
                return;
            }

            var text = Encoding.UTF8.GetString(buffer, 0, total);
            var loaded = JsonSerializer.Deserialize<Curriculum>(text, Options);
            if (loaded is null)
            {
                Fail("Lesson content could not be read.");
                return;
            }
            Curriculum = loaded;
            if (!Index())
            {
                Fail("Lesson content contains duplicate vocabulary entries.");
                return;
            }
            LoadIssue = "";
        }
        catch (OutOfMemoryException)
        {
            Fail("Lesson content is too large to load.");
        }
        catch (Exception)
        {
            Fail("Lesson content could not be read. Please check the content files or reinstall the app.");
        }
    }

    private void Fail(string message)
    {
        Curriculum = new Curriculum();
        VocabByKey.Clear();
        LoadIssue = message;
    }

    /// <summary>Builds the key index, rejecting duplicate keys instead of silently overwriting.</summary>
    private bool Index()
    {
        VocabByKey.Clear();
        foreach (var level in Curriculum.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        foreach (var v in lesson.Vocabulary)
        {
            var key = lesson.Id + ":" + v.Id;
            if (!VocabByKey.TryAdd(key, v)) return false;
        }
        return true;
    }

    public IEnumerable<string> AllItemKeys => VocabByKey.Keys;

    public IEnumerable<(string Key, VocabItem Item)> AllItems()
        => VocabByKey.Select(kv => (kv.Key, kv.Value));
}

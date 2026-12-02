using System.Text.Json;
using ChineseLearningApp.Models;

namespace ChineseLearningApp.Services;

public enum DictionaryDirection
{
    EnglishToChinese,
    ChineseToEnglish
}

public sealed class DictionaryEntry
{
    public string Hanzi { get; init; } = "";
    public string Pinyin { get; init; } = "";
    public int Level { get; init; }
    public string FullGloss { get; init; } = "";
    public string Register { get; init; } = "neutral";
    public string Note { get; init; } = "";
    public IReadOnlyList<string> Senses { get; init; } = Array.Empty<string>();
    public string Source { get; init; } = "lesson";
}

public sealed class DictionaryHit
{
    public string Key { get; init; } = "";
    public string Hanzi { get; init; } = "";
    public string Pinyin { get; init; } = "";
    public string Level { get; init; } = "";
    public string Register { get; init; } = "neutral";
    public string Note { get; init; } = "";
    public string Meanings { get; init; } = "";
    public bool IsSaved { get; set; }
    public string SaveLabel => IsSaved ? "Saved" : "Save word";
}

public sealed class DictionarySearchResult
{
    public int Total { get; init; }
    public IReadOnlyList<DictionaryHit> Hits { get; init; } = Array.Empty<DictionaryHit>();
}

/// <summary>
/// Offline lookup that combines lesson words with bundled offline dictionaries
/// (CC-CEDICT and ECDICT) and the original everyday/slang corpus. All data ships
/// with the app, so lookups make no network calls. Attribution is on the About page.
/// </summary>
public sealed class DictionaryService
{
    private const int MaxPostingsPerToken = 3000;
    private const long MaxFullFileBytes = 64_000_000;
    private const int MaxScoredCandidates = 12_000;

    private static readonly HashSet<string> EnglishStopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "to", "of", "and", "or", "in", "for", "on", "at", "be",
        "is", "are", "with", "from", "that", "this", "it", "as", "by"
    };

    // A compact record per corpus row: the full corpus has hundreds of thousands
    // of rows, so avoid reflection-created DTO objects and unused collections.
    private readonly record struct FullRecord(string Hanzi, string Pinyin, string English, string Source);

    // Lesson words and the extended corpus are kept separate so a later rebuild
    // of the lesson index (for example by the Word list page) cannot drop extras.
    private readonly List<DictionaryEntry> _baseEntries = new();
    private readonly List<DictionaryEntry> _extraEntries = new();
    private readonly List<DictionaryEntry> _entries = new();

    // Full offline corpus (CC-CEDICT + ECDICT). It is loaded and indexed on a
    // background thread, then published in one shot. Searches never wait for it:
    // lesson/extra hits are returned immediately while loading is in progress.
    private readonly object _fullSync = new();
    private List<FullRecord> _fullEntries = new();
    private Dictionary<string, List<int>>? _enIndex;
    private Dictionary<string, List<int>>? _zhIndex;
    private Dictionary<string, List<int>>? _pinyinIndex;
    private Dictionary<string, List<int>>? _zhHeadIndex;
    private volatile bool _fullLoaded;
    private volatile string _fullStatus = "";
    private bool _fullLoadStarted;

    /// <summary>True once the background load has finished (successfully or with an empty index).</summary>
    public bool FullReady => _fullLoaded;

    /// <summary>Empty on success; a short explanation when the full corpus could not be loaded.</summary>
    public string FullStatus => _fullStatus;

    /// <summary>Informational status about the optional extended dictionary; never a warning.</summary>
    public string ExtraStatus { get; private set; } = "";

    /// <summary>Raised from the background thread when the full corpus is ready or has failed.</summary>
    public event EventHandler? FullDictionaryLoaded;

    private void Recompose()
    {
        _entries.Clear();
        _entries.AddRange(_baseEntries);
        _entries.AddRange(_extraEntries);
    }

    public int EntryCount => _entries.Count;

    public void Build(ContentService content)
    {
        _baseEntries.Clear();
        // Merge homographs only when both the characters and the reading match.
        var senses = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var meta = new Dictionary<string, (string Hanzi, string Pinyin, int Level, string Full)>(StringComparer.Ordinal);

        foreach (var level in content.Curriculum.Levels)
        foreach (var unit in level.Units)
        foreach (var lesson in unit.Lessons)
        foreach (var v in lesson.Vocabulary)
        {
            var key = v.Hanzi + "|" + v.Pinyin;
            if (!meta.TryGetValue(key, out var existing))
                meta[key] = (v.Hanzi, v.Pinyin, level.Number, v.English);
            else if (existing.Full.Length == 0)
                meta[key] = (existing.Hanzi, existing.Pinyin, existing.Level, v.English);

            if (!senses.TryGetValue(key, out var list))
            {
                list = new List<string>();
                senses[key] = list;
            }
            foreach (var sense in SplitSenses(v.English))
                if (!list.Any(s => s.Equals(sense, StringComparison.OrdinalIgnoreCase)))
                    list.Add(sense);
        }

        foreach (var kv in meta)
            _baseEntries.Add(new DictionaryEntry
            {
                Hanzi = kv.Value.Hanzi,
                Pinyin = kv.Value.Pinyin,
                Level = kv.Value.Level,
                FullGloss = kv.Value.Full,
                Senses = senses.TryGetValue(kv.Key, out var list) ? list : new List<string>()
            });
        Recompose();

        // Start the expensive full-corpus work once, off the UI thread. Build() is
        // called from several pages, so the guard keeps this to a single load.
        StartFullLoad();
    }

    /// <summary>Split a gloss into distinct senses so one lookup can show several translations.</summary>
    private static IEnumerable<string> SplitSenses(string gloss)
    {
        var parts = (gloss ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            // Glosses without semicolons often use commas for alternative senses.
            foreach (var piece in part.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var text = piece.Trim();
                if (text.StartsWith("or ", StringComparison.OrdinalIgnoreCase) && text.Length > 3)
                    yield return text[3..].Trim();
                else if (text.Length > 1)
                    yield return text;
            }
        }
    }

    /// <summary>
    /// Adds the separately authored everyday/slang/proanity corpus. All prose is
    /// original and bundled with the app; register labels warn the learner that a
    /// term is informal or vulgar rather than presenting it as neutral vocabulary.
    /// </summary>
    public string LoadExtra()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Assets", "Content", "dictionary-extra.json");
        try
        {
            if (!File.Exists(file))
            {
                ExtraStatus = "No extended dictionary is bundled.";
                return "";
            }
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > 8_000_000)
            {
                ExtraStatus = "The extended dictionary is too large to load.";
                return ExtraStatus;
            }
            using var reader = new StreamReader(stream);
            var data = JsonSerializer.Deserialize<ExtraDictionaryData>(reader.ReadToEnd(),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true, MaxDepth = 16 });
            if (data?.Version != 1 || data.Entries is null)
            {
                ExtraStatus = "The extended dictionary could not be read.";
                return ExtraStatus;
            }
            var added = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var existing in _baseEntries)
                seen.Add(existing.Hanzi + "|" + existing.Pinyin);
            _extraEntries.Clear();
            foreach (var item in data.Entries)
            {
                if (string.IsNullOrWhiteSpace(item.Hanzi) || string.IsNullOrWhiteSpace(item.Pinyin) ||
                    string.IsNullOrWhiteSpace(item.English))
                    continue;
                var key = item.Hanzi + "|" + item.Pinyin;
                if (!seen.Add(key)) continue;
                _extraEntries.Add(new DictionaryEntry
                {
                    Hanzi = item.Hanzi,
                    Pinyin = item.Pinyin,
                    Level = 0,
                    FullGloss = item.English,
                    Register = string.IsNullOrWhiteSpace(item.Register) ? "neutral" : item.Register,
                    Note = item.Note ?? "",
                    Senses = SplitSenses(item.English).ToList()
                });
                added++;
            }
            Recompose();
            // Success is informational, not a warning: keep it out of NoticeText.
            ExtraStatus = $"Added {added} extra entries.";
            return "";
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "dictionary-extra");
            ExtraStatus = "The extended dictionary could not be read.";
            return ExtraStatus;
        }
    }

    private void StartFullLoad()
    {
        lock (_fullSync)
        {
            if (_fullLoadStarted) return;
            _fullLoadStarted = true;
        }
        _ = Task.Run(LoadFullCorpus);
    }

    /// <summary>
    /// Reads and indexes the bundled CC-CEDICT + ECDICT corpus entirely in the
    /// background. Nothing here touches UI state; the finished data is published
    /// atomically by PublishFull(). Licensing/attribution is on the About page.
    /// </summary>
    private void LoadFullCorpus()
    {
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Assets", "Content", "dictionary-full.json");
            if (!File.Exists(file))
                throw new InvalidDataException("Full dictionary file is missing.");

            byte[] bytes;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                // Single-handle size check: never check a separate FileInfo.Length
                // and then allocate from it (TOCTOU / oversized allocation).
                if (stream.Length > MaxFullFileBytes || stream.Length > int.MaxValue)
                    throw new InvalidDataException("Full dictionary file is too large.");
                bytes = new byte[(int)stream.Length];
                stream.ReadExactly(bytes);
            }

            var entries = ParseFullCorpus(bytes);
            BuildFullIndexes(entries, out var en, out var zh, out var pin, out var head);
            PublishFull(entries, en, zh, pin, head, "");
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "dictionary-full");
            // A failed load still completes the background phase: publish empty
            // indexes so searches stop waiting and the notice explains why.
            BuildFullIndexes(new List<FullRecord>(), out var en, out var zh, out var pin, out var head);
            PublishFull(new List<FullRecord>(), en, zh, pin, head,
                "The full dictionary could not be loaded.");
        }
        // Raise once, after state is published and outside the try/catch so a
        // subscriber exception cannot be mistaken for a load failure.
        FullDictionaryLoaded?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Streaming Utf8JsonReader parse: no 372k reflection DTOs and no giant intermediate string.</summary>
    private static List<FullRecord> ParseFullCorpus(byte[] json)
    {
        var span = json.AsSpan();
        if (span.Length >= 3 && span[0] == 0xEF && span[1] == 0xBB && span[2] == 0xBF)
            span = span[3..];
        var reader = new Utf8JsonReader(span, new JsonReaderOptions
        {
            MaxDepth = 16,
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        });
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            throw new InvalidDataException("Full dictionary JSON is invalid.");

        var version = -1;
        var records = new List<FullRecord>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject) break;
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                reader.Skip();
                continue;
            }

            if (reader.ValueTextEquals("version"u8))
            {
                if (reader.Read() && reader.TokenType == JsonTokenType.Number)
                    version = reader.GetInt32();
                else
                    reader.Skip();
                continue;
            }

            if (reader.ValueTextEquals("entries"u8))
            {
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray)
                {
                    reader.Skip();
                    continue;
                }
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType != JsonTokenType.StartObject)
                    {
                        reader.Skip();
                        continue;
                    }

                    string? hanzi = null, pinyin = null, english = null, source = null;
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                    {
                        if (reader.TokenType != JsonTokenType.PropertyName)
                        {
                            reader.Skip();
                            continue;
                        }
                        if (reader.ValueTextEquals("hanzi"u8)) hanzi = ReadJsonString(ref reader);
                        else if (reader.ValueTextEquals("pinyin"u8)) pinyin = ReadJsonString(ref reader);
                        else if (reader.ValueTextEquals("english"u8)) english = ReadJsonString(ref reader);
                        else if (reader.ValueTextEquals("source"u8)) source = ReadJsonString(ref reader);
                        else { reader.Read(); reader.Skip(); }
                    }

                    if (string.IsNullOrWhiteSpace(hanzi) || string.IsNullOrWhiteSpace(english)) continue;
                    var key = hanzi + "|" + (pinyin ?? "");
                    if (!known.Add(key)) continue;
                    records.Add(new FullRecord(hanzi, pinyin ?? "", english,
                        string.IsNullOrWhiteSpace(source) ? "full" : source));
                }
                continue;
            }

            reader.Read();
            reader.Skip();
        }

        if (version != 1) throw new InvalidDataException("Unsupported full dictionary version.");
        return records;
    }

    private static string? ReadJsonString(ref Utf8JsonReader reader)
    {
        if (!reader.Read()) return null;
        if (reader.TokenType == JsonTokenType.String) return reader.GetString();
        if (reader.TokenType == JsonTokenType.Null) return null;
        reader.Skip();
        return null;
    }

    private void PublishFull(List<FullRecord> entries,
        Dictionary<string, List<int>> en,
        Dictionary<string, List<int>> zh,
        Dictionary<string, List<int>> pin,
        Dictionary<string, List<int>> head,
        string status)
    {
        lock (_fullSync)
        {
            _fullEntries = entries;
            _enIndex = en;
            _zhIndex = zh;
            _pinyinIndex = pin;
            _zhHeadIndex = head;
            _fullStatus = status;
            // Set last: once ready, every published field is already complete.
            _fullLoaded = true;
        }
    }

    private static void AddIndex(Dictionary<string, List<int>> index, string key, int id)
    {
        if (!index.TryGetValue(key, out var list))
        {
            list = new List<int>();
            index[key] = list;
        }
        // Bounded postings keep a common token (or single Chinese character)
        // from making a single keystroke scan the whole corpus.
        if (list.Count >= MaxPostingsPerToken) return;
        list.Add(id);
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var current = new System.Text.StringBuilder();
        foreach (var ch in (text ?? "").ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
            }
            else
            {
                if (current.Length >= 2) yield return current.ToString();
                current.Clear();
            }
        }
        if (current.Length >= 2) yield return current.ToString();
    }

    private static void BuildFullIndexes(List<FullRecord> entries,
        out Dictionary<string, List<int>> en,
        out Dictionary<string, List<int>> zh,
        out Dictionary<string, List<int>> pin,
        out Dictionary<string, List<int>> head)
    {
        en = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        zh = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        pin = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        head = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!string.IsNullOrWhiteSpace(e.Hanzi))
            {
                AddIndex(zh, e.Hanzi, i);
                // Real prefix index: the old lookup of a single character in the
                // full-word index never matched anything.
                AddIndex(head, e.Hanzi[0].ToString(), i);
                if (e.Hanzi.Length > 1) AddIndex(head, e.Hanzi.Substring(0, 2), i);
            }
            if (!string.IsNullOrWhiteSpace(e.Pinyin)) AddIndex(pin, e.Pinyin, i);
            foreach (var token in Tokenize(e.English))
                if (!EnglishStopWords.Contains(token))
                    AddIndex(en, token, i);
        }
    }

    private static string FullLevelLabel(string source) => source switch
    {
        "cedict" => "CC-CEDICT",
        "ecdict" => "ECDICT",
        _ => "Dictionary"
    };

    private void AddFullHits(string q, DictionaryDirection direction, int takePerToken,
        List<(DictionaryEntry Entry, string Meanings, int Rank)> found)
    {
        // Never block a keystroke on the background load.
        if (!_fullLoaded) return;
        List<FullRecord> entries;
        Dictionary<string, List<int>>? en, zh, pin, head;
        lock (_fullSync)
        {
            entries = _fullEntries;
            en = _enIndex;
            zh = _zhIndex;
            pin = _pinyinIndex;
            head = _zhHeadIndex;
        }
        if (en is null || zh is null || pin is null || head is null || entries.Count == 0) return;
        var scores = new Dictionary<int, int>();

        void Bump(List<int>? ids, int weight)
        {
            if (ids is null) return;
            var n = 0;
            foreach (var id in ids)
            {
                // Bound the whole query, not just one token: without this a
                // keystroke could score tens of thousands of candidates.
                if (scores.Count >= MaxScoredCandidates) return;
                scores[id] = scores.TryGetValue(id, out var v) ? v + weight : weight;
                if (++n >= takePerToken) break;
            }
        }

        if (direction == DictionaryDirection.ChineseToEnglish)
        {
            Bump(zh.TryGetValue(q, out var exact) ? exact : null, 3);
            Bump(pin.TryGetValue(q, out var pinIds) ? pinIds : null, 3);
            // Prefix fallback now uses the character/head index built at load time.
            // Prefer the two-character head; only fall back to one character when
            // that produced no candidates.
            if (scores.Count == 0 && q.Length > 0)
            {
                if (q.Length >= 2 && head.TryGetValue(q.Substring(0, 2), out var head2))
                    Bump(head2, 1);
                if (scores.Count == 0 && head.TryGetValue(q.Substring(0, 1), out var head1))
                    Bump(head1, 1);
            }
        }
        else
        {
            var tokens = Tokenize(q).Take(4).ToList();
            foreach (var token in tokens)
                if (!EnglishStopWords.Contains(token))
                    Bump(en.TryGetValue(token, out var ids) ? ids : null, 2);
        }

        foreach (var kv in scores)
        {
            if (kv.Key < 0 || kv.Key >= entries.Count) continue;
            var e = entries[kv.Key];
            var rank = kv.Value >= 3 ? 2 : 3;
            found.Add((new DictionaryEntry
            {
                Hanzi = e.Hanzi,
                Pinyin = e.Pinyin,
                Level = 0,
                FullGloss = e.English,
                Source = e.Source
            }, e.English, rank));
        }
    }

    public IReadOnlyList<DictionaryHit> Browse(int level, string query, int limit = 200)
    {
        var q = (query ?? "").Trim();
        return _entries
            .Where(e => level == 0 || e.Level == level)
            .Where(e => q.Length == 0 || e.Hanzi.Contains(q, StringComparison.Ordinal) ||
                        e.Pinyin.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        e.FullGloss.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.Level)
            .ThenBy(e => e.Hanzi, StringComparer.Ordinal)
            .Take(Math.Max(1, limit))
            .Select(e => new DictionaryHit
            {
                Key = e.Hanzi + "|" + e.Pinyin,
                Hanzi = e.Hanzi,
                Pinyin = e.Pinyin,
                Level = "HSK " + e.Level,
                Meanings = string.IsNullOrWhiteSpace(e.FullGloss)
                    ? string.Join(" · ", e.Senses)
                    : e.FullGloss
            })
            .ToList();
    }

    public DictionarySearchResult Search(string query, DictionaryDirection direction, int limit = 80)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0)
            return new DictionarySearchResult { Total = 0, Hits = Array.Empty<DictionaryHit>() };

        var found = new List<(DictionaryEntry Entry, string Meanings, int Rank)>();

        if (direction == DictionaryDirection.ChineseToEnglish)
        {
            foreach (var entry in _entries)
            {
                if (!entry.Hanzi.Contains(q, StringComparison.Ordinal) &&
                    !entry.Pinyin.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;
                var rank = entry.Hanzi.Equals(q, StringComparison.Ordinal) ? 0 : 1;
                found.Add((entry, string.Join(" · ", entry.Senses), rank));
            }
        }
        else
        {
            foreach (var entry in _entries)
            {
                var matching = entry.Senses
                    .Where(s => s.Contains(q, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (matching.Count == 0)
                {
                    if (!entry.FullGloss.Contains(q, StringComparison.OrdinalIgnoreCase))
                        continue;
                    matching = entry.Senses.ToList();
                }
                var ordered = matching
                    .Concat(entry.Senses.Where(s => !matching.Contains(s, StringComparer.OrdinalIgnoreCase)))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(5)
                    .ToList();
                var exact = matching.Any(s => s.Equals(q, StringComparison.OrdinalIgnoreCase)) ? 0 : 1;
                found.Add((entry, string.Join(" · ", ordered), exact));
            }
        }

        AddFullHits(q, direction, MaxPostingsPerToken, found);

        var hits = found
            .OrderBy(f => f.Rank)
            .ThenBy(f => f.Entry.Pinyin, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Max(1, limit))
            .Select(f => new DictionaryHit
            {
                Key = f.Entry.Hanzi + "|" + f.Entry.Pinyin,
                Hanzi = f.Entry.Hanzi,
                Pinyin = f.Entry.Pinyin,
                Level = f.Entry.Source != "lesson"
                    ? FullLevelLabel(f.Entry.Source)
                    : f.Entry.Level == 0 ? "Extra" : "HSK " + f.Entry.Level,
                Register = f.Entry.Register,
                Note = f.Entry.Note,
                Meanings = string.IsNullOrWhiteSpace(f.Meanings) ? f.Entry.FullGloss : f.Meanings
            })
            .ToList();

        return new DictionarySearchResult { Total = found.Count, Hits = hits };
    }

    private sealed class ExtraDictionaryData
    {
        public int Version { get; set; }
        public List<ExtraEntry> Entries { get; set; } = new();
    }

    private sealed class ExtraEntry
    {
        public string Hanzi { get; set; } = "";
        public string Pinyin { get; set; } = "";
        public string English { get; set; } = "";
        public string Register { get; set; } = "neutral";
        public string Note { get; set; } = "";
    }
}

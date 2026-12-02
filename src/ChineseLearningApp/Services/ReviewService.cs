using ChineseLearningApp.Models;

namespace ChineseLearningApp.Services;

public sealed class ReviewService
{
    public static readonly string[] SkillNames = { "Recognition", "Meaning", "Pinyin" };

    /// <summary>Upper bound for spaced-repetition intervals (10 years).</summary>
    public const int MaxIntervalDays = 3650;
    public const int MaxRepetitions = 100000;

    private readonly ProgressService _progress;

    public ReviewService(ProgressService progress) => _progress = progress;

    /// <summary>
    /// Read-only confidence lookup. Unlike ItemProgress.Skill(name), this never
    /// inserts a zero-score skill into live progress during a read-only refresh.
    /// </summary>
    public static int ConfidenceOf(ItemProgress? item, string skill)
        => (item?.Skills != null
            && item.Skills.TryGetValue(skill, out var score)
            && score != null)
            ? score.Confidence
            : 0;

    /// <summary>Read-only lookup by key; missing items are never created.</summary>
    public bool IsMastered(string key)
        => _progress.TryGetItem(key, out var item) && item != null && IsMastered(item);

    public bool IsMastered(ItemProgress item)
        => item?.Skills != null
           && SkillNames.All(n => item.Skills.TryGetValue(n, out var s) && s != null && s.Confidence >= 3);

    public void Answer(string key, Skill skill, bool correct)
    {
        var item = _progress.Item(key);
        var score = item.Skill(skill.ToString());

        if (correct)
        {
            score.Repetitions = Math.Min(MaxRepetitions, score.Repetitions + 1);
            score.Confidence = Math.Min(4, score.Confidence + 1);
            var baseInterval = Math.Clamp(score.IntervalDays, 0, MaxIntervalDays);
            score.IntervalDays = score.Repetitions switch
            {
                1 => 1,
                2 => 3,
                _ => Math.Min(MaxIntervalDays, Math.Max(1, baseInterval * 2))
            };
        }
        else
        {
            score.Repetitions = 0;
            score.Confidence = Math.Max(0, score.Confidence - 2);
            score.IntervalDays = 0;
        }

        var mastered = IsMastered(item);
        if (mastered && item.MasteredAt == null)
        {
            item.MasteredAt = DateTimeOffset.UtcNow;
            _progress.RecordEvent(key, "mastered", true);
        }
        else if (!mastered)
        {
            item.MasteredAt = null;
        }

        // Clamp before AddDays so a corrupted or very old interval can never
        // push DueAt out of the representable range.
        var shortestInterval = item.Skills.Count == 0
            ? 0
            : item.Skills.Values.Min(s => s == null ? 0 : Math.Clamp(s.IntervalDays, 0, MaxIntervalDays));
        item.DueAt = DateTimeOffset.UtcNow.AddDays(Math.Clamp(shortestInterval, 0, MaxIntervalDays));

        _progress.RecordEvent(key, correct ? "correct" : "wrong", correct);
        _progress.Save();
    }

    public List<string> Due(IEnumerable<string> keys)
    {
        var now = DateTimeOffset.UtcNow;
        return keys.Where(k =>
            _progress.TryGetItem(k, out var item)
            && item != null
            && item.IntroducedAt != null
            && item.DueAt <= now).ToList();
    }

    public int MasteredCount(IEnumerable<string> keys)
        => keys.Count(k =>
            _progress.TryGetItem(k, out var item)
            && item != null
            && item.IntroducedAt != null
            && IsMastered(item));
}

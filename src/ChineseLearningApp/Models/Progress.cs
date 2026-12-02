namespace ChineseLearningApp.Models;

public sealed class ProgressData
{
    // Version 1 is the existing shape; files without a version are treated as 1.
    public int Version { get; set; } = 1;
    public Dictionary<string, ItemProgress> Items { get; set; } = new();
    public List<ProgressEvent> Events { get; set; } = new();
}

public sealed class ItemProgress
{
    public Dictionary<string, SkillScore> Skills { get; set; } = new();
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? IntroducedAt { get; set; }
    public DateTimeOffset? MasteredAt { get; set; }

    public SkillScore Skill(string name)
    {
        if (!Skills.TryGetValue(name, out var score))
        {
            score = new SkillScore();
            Skills[name] = score;
        }
        return score;
    }
}

public sealed class SkillScore
{
    public int Confidence { get; set; }
    public int IntervalDays { get; set; }
    public int Repetitions { get; set; }
}

public sealed class ProgressEvent
{
    public DateTimeOffset At { get; set; }
    public string ItemKey { get; set; } = "";
    public string Kind { get; set; } = "";
    public bool Correct { get; set; }
}

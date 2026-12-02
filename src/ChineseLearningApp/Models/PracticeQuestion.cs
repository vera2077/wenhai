namespace ChineseLearningApp.Models;

public enum Skill
{
    Recognition,
    Meaning,
    Pinyin
}

public sealed class PracticeQuestion
{
    public string ItemKey { get; set; } = "";
    public Skill Skill { get; set; }
    public string Prompt { get; set; } = "";
    public string Subtext { get; set; } = "";
    public List<string> Options { get; set; } = new();
    public string CorrectAnswer { get; set; } = "";
    public string Explanation { get; set; } = "";
    public string Audio { get; set; } = "";
}

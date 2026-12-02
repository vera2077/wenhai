using System.Text.Json.Serialization;

namespace ChineseLearningApp.Models;

public sealed class Curriculum
{
    [JsonPropertyName("levels")]
    public List<Level> Levels { get; set; } = new();
}

public sealed class Level
{
    [JsonPropertyName("number")] public int Number { get; set; }
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("units")] public List<Unit> Units { get; set; } = new();
}

public sealed class Unit
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("lessons")] public List<Lesson> Lessons { get; set; } = new();
}

public sealed class Lesson
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("lecture")] public List<LectureBlock> Lecture { get; set; } = new();
    [JsonPropertyName("vocabulary")] public List<VocabItem> Vocabulary { get; set; } = new();
    [JsonPropertyName("sentences")] public List<ExampleSentence> Sentences { get; set; } = new();
}

public sealed class LectureBlock : ObservableObject
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("language")] public string Language { get; set; } = "en";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("pinyin")] public string Pinyin { get; set; } = "";
    [JsonPropertyName("translation")] public string Translation { get; set; } = "";
    [JsonPropertyName("audio")] public string Audio { get; set; } = "";

    private bool _pinyinVisible = true;
    [JsonIgnore]
    public bool PinyinVisible
    {
        get => _pinyinVisible;
        set => SetProperty(ref _pinyinVisible, value);
    }
}

public sealed class VocabItem
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("hanzi")] public string Hanzi { get; set; } = "";
    [JsonPropertyName("pinyin")] public string Pinyin { get; set; } = "";
    [JsonPropertyName("english")] public string English { get; set; } = "";
    [JsonPropertyName("audio")] public string Audio { get; set; } = "";
}

public sealed class ExampleSentence
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("hanzi")] public string Hanzi { get; set; } = "";
    [JsonPropertyName("pinyin")] public string Pinyin { get; set; } = "";
    [JsonPropertyName("english")] public string English { get; set; } = "";
    [JsonPropertyName("audio")] public string Audio { get; set; } = "";
}

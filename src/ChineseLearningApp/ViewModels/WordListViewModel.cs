using System.Collections.ObjectModel;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class WordListViewModel : ObservableObject
{
    private readonly DictionaryService _dictionary;
    private readonly SavedWordsService _saved;
    private readonly ContentService _content;

    private string _shellNotice = "";
    private string _actionNotice = "";

    public WordListViewModel(DictionaryService dictionary, SavedWordsService saved, ContentService content)
    {
        _dictionary = dictionary;
        _saved = saved;
        _content = content;
        ToggleSaveCommand = new RelayCommand(p => ToggleSave(p as DictionaryHit));
    }

    public ObservableCollection<DictionaryHit> Results { get; } = new();

    public string[] Levels { get; } =
    {
        "All levels", "HSK 1", "HSK 2", "HSK 3", "HSK 4", "HSK 5", "HSK 6", "HSK 7"
    };

    private int _levelIndex;
    public int LevelIndex
    {
        get => _levelIndex;
        set { if (SetProperty(ref _levelIndex, value)) Refresh(); }
    }

    private string _query = "";
    public string Query
    {
        get => _query;
        set { if (SetProperty(ref _query, value ?? "")) Refresh(); }
    }

    private string _summaryText = "";
    public string SummaryText { get => _summaryText; private set => SetProperty(ref _summaryText, value); }

    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    public ICommand ToggleSaveCommand { get; }

    public void Build()
    {
        _dictionary.Build(_content);
        Refresh();
    }

    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        _actionNotice = "";
        ComposeNotice();
    }

    private void ToggleSave(DictionaryHit? hit)
    {
        if (hit is null) return;
        // Meanings are the lesson glosses joined in the same form as the senses list.
        _saved.Toggle(hit.Key, hit.Hanzi, hit.Pinyin, hit.Meanings);
        Refresh();
        _actionNotice = _saved.IsSaved(hit.Key) ? "Saved " + hit.Hanzi + "." : "Removed " + hit.Hanzi + ".";
        ComposeNotice();
    }

    private void Refresh()
    {
        var hits = _dictionary.Browse(LevelIndex, Query, 200);
        Results.Clear();
        foreach (var hit in hits)
        {
            hit.IsSaved = _saved.IsSaved(hit.Key);
            Results.Add(hit);
        }
        SummaryText = Results.Count == 0
            ? "No words match. Try a different query or level."
            : Results.Count >= 200
                ? Results.Count + " words shown (first 200 — refine your search to see more)."
                : Results.Count + " words shown.";
        ComposeNotice();
    }

    private void ComposeNotice()
    {
        var parts = new[] { _shellNotice, _actionNotice, _saved.SaveIssue, _content.LoadIssue }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToArray();
        NoticeText = parts.Length == 0 ? "" : string.Join(" ", parts);
    }
}

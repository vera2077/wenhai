using System.Collections.ObjectModel;
using ChineseLearningApp.Services;
using Microsoft.UI.Dispatching;

namespace ChineseLearningApp.ViewModels;

public sealed class DictionaryViewModel : ObservableObject, IDisposable
{
    private const string LookupHint =
        "Type a word to look it up. Combines lesson words with bundled offline dictionaries (CC-CEDICT and ECDICT) and the original slang corpus.";

    private readonly DictionaryService _dictionary;
    private readonly ContentService _content;
    private readonly SettingsService _settings;
    private readonly DispatcherQueue? _dispatcher;
    private DispatcherQueueTimer? _searchTimer;
    private bool _loadStarted;
    private bool _isLoading;
    private bool _isDisposed;
    private string _shellNotice = "";
    private string _dictionaryExtraNotice = "";

    public ObservableCollection<DictionaryHit> Results { get; } = new();

    private string _query = "";
    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value ?? ""))
                ScheduleSearch();
        }
    }

    private int _directionIndex;
    public int DirectionIndex
    {
        get => _directionIndex;
        set
        {
            if (SetProperty(ref _directionIndex, value))
                ScheduleSearch();
        }
    }

    public string[] Directions { get; } =
    {
        "English → Chinese",
        "Chinese → English"
    };

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    private string _summaryText = LookupHint;
    public string SummaryText { get => _summaryText; private set => SetProperty(ref _summaryText, value); }

    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    public DictionaryViewModel(DictionaryService dictionary, ContentService content, SettingsService settings)
    {
        _dictionary = dictionary;
        _content = content;
        _settings = settings;

        // One timer for the whole page; every keystroke restarts its countdown.
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        if (_dispatcher is not null)
        {
            _searchTimer = _dispatcher.CreateTimer();
            _searchTimer.Interval = TimeSpan.FromMilliseconds(150);
            _searchTimer.Tick += SearchTimerTick;
        }
        _dictionary.FullDictionaryLoaded += OnFullDictionaryLoaded;
    }

    public void Build()
    {
        // The full corpus load is started inside _dictionary.Build; set the
        // indicator first so an early completion event cannot be overwritten.
        IsLoading = true;
        _dictionary.Build(_content);
        if (_dictionary.FullReady)
            IsLoading = false;
        var extraStatus = _dictionary.LoadExtra();
        if (!string.IsNullOrWhiteSpace(extraStatus))
            _dictionaryExtraNotice = extraStatus;
        _loadStarted = true;
        ComposeNotice();
        if (_dictionary.EntryCount == 0)
            SetSummary("The dictionary is empty because lesson content could not be loaded.");
        else
            ScheduleSearch();
    }

    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        ComposeNotice();
    }

    private void ComposeNotice()
    {
        var issues = new[]
            {
                _shellNotice, _content.LoadIssue, _settings.SaveIssue,
                _dictionaryExtraNotice, _dictionary.FullStatus
            }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            // Informational status (e.g. "Added N extra entries.") is not a
            // warning and must not be shown in the caution-styled notice.
            // Do not filter by ExtraStatus here: genuine extra-corpus failures
            // reuse that string and must stay visible.
            .Where(s => !s.StartsWith("Added ", StringComparison.Ordinal))
            .ToArray();
        NoticeText = issues.Length == 0 ? "" : string.Join(" ", issues);
    }

    private void ScheduleSearch()
    {
        if (_isDisposed) return;
        if (_searchTimer is null)
        {
            // No UI queue (headless use): keep the old immediate behaviour.
            Search();
            return;
        }
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void SearchTimerTick(DispatcherQueueTimer sender, object args)
    {
        _searchTimer?.Stop();
        Search();
    }

    /// <summary>Fired on the loading thread; marshal before touching Results.</summary>
    private void OnFullDictionaryLoaded(object? sender, EventArgs e)
    {
        if (_isDisposed || _dispatcher is null) return;
        if (!_dispatcher.TryEnqueue(RefreshAfterFullLoad))
            Diagnostics.Log(new InvalidOperationException("Could not enqueue the dictionary refresh on the UI thread."), "dictionary-refresh");
    }

    private void RefreshAfterFullLoad()
    {
        if (_isDisposed) return;
        IsLoading = false;
        ComposeNotice();
        // Full-corpus hits are now available; show them without another keystroke.
        Search();
    }

    private void SetSummary(string text)
    {
        SummaryText = _loadStarted && !_dictionary.FullReady
            ? text + " Full dictionary is loading in the background…"
            : text;
    }

    private void Search()
    {
        var query = Query.Trim();
        if (query.Length == 0)
        {
            Results.Clear();
            SetSummary(_dictionary.EntryCount == 0
                ? "The dictionary is empty because lesson content could not be loaded."
                : LookupHint);
            return;
        }

        var direction = DirectionIndex == 1
            ? DictionaryDirection.ChineseToEnglish
            : DictionaryDirection.EnglishToChinese;
        var result = _dictionary.Search(query, direction);

        Results.Clear();
        foreach (var hit in result.Hits)
            Results.Add(hit);

        SetSummary(result.Total == 0
            ? $"No matches for “{query}”."
            : result.Total > Results.Count
                ? $"{result.Total} matches for “{query}” — showing the best {Results.Count}. Refine the search to see more."
                : $"{result.Total} matches for “{query}”.");
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        _dictionary.FullDictionaryLoaded -= OnFullDictionaryLoaded;
        if (_searchTimer is not null)
        {
            _searchTimer.Stop();
            _searchTimer.Tick -= SearchTimerTick;
            _searchTimer = null;
        }
    }
}

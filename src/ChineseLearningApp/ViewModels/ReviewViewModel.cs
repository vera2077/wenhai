using System.Collections.ObjectModel;
using ChineseLearningApp.Models;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class ReviewRow
{
    public string Key { get; init; } = "";
    public string Hanzi { get; init; } = "";
    public string Pinyin { get; init; } = "";
    public string English { get; init; } = "";
    public string SkillName { get; init; } = "";
    public string WeaknessText { get; init; } = "";
    public ICommand PlayCommand { get; init; } = new RelayCommand(_ => { });
    public ICommand CorrectCommand { get; init; } = new RelayCommand(_ => { });
    public ICommand WrongCommand { get; init; } = new RelayCommand(_ => { });
}

public sealed class ReviewViewModel : ObservableObject
{
    private readonly ContentService _content;
    private readonly ProgressService _progress;
    private readonly ReviewService _review;
    private readonly AudioService _audio;
    private readonly SettingsService? _settings;
    private readonly Action? _refreshStatus;

    public ObservableCollection<ReviewRow> Rows { get; } = new();

    public string EmptyText => Rows.Count == 0
        ? "Nothing is due right now. Come back whenever you like — there is no daily requirement."
        : "";

    public string SummaryText
    {
        get
        {
            if (Rows.Count > 0) return $"{Rows.Count} due · oldest-due and weakest first";
            if (!string.IsNullOrWhiteSpace(_content.LoadIssue)) return "";
            var introduced = _content.AllItemKeys.Any(k =>
                _progress.TryGetItem(k, out var item) && item?.IntroducedAt != null);
            return introduced ? "" : "Nothing is due yet. Open a lesson when you are ready.";
        }
    }

    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    private string _localNotice = "";
    private string _shellNotice = "";

    public ReviewViewModel(
        ContentService content,
        ProgressService progress,
        ReviewService review,
        AudioService audio,
        SettingsService? settings = null,
        Action? refreshStatus = null)
    {
        _content = content;
        _progress = progress;
        _review = review;
        _audio = audio;
        _settings = settings;
        _refreshStatus = refreshStatus;
    }

    /// <summary>Used by the shell to surface a persistent setup failure.</summary>
    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        RefreshNotice();
    }

    private void RefreshNotice()
    {
        var issues = new[]
        {
            _localNotice,
            _shellNotice,
            _content.LoadIssue,
            _progress.LoadIssue,
            _progress.SaveIssue,
            _settings?.SaveIssue
        }.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        NoticeText = string.Join(" ", issues);
    }

    public void Refresh()
    {
        // A fresh page must not keep a stale narration/save message.
        _localNotice = "";
        RebuildRows();
        RefreshNotice();
    }

    private void RebuildRows()
    {
        Rows.Clear();

        var due = _review.Due(_content.AllItemKeys).ToHashSet();

        var ordered = _content.AllItems()
            .Where(pair => due.Contains(pair.Key))
            .OrderBy(pair => _progress.TryGetItem(pair.Key, out var p) ? p?.DueAt ?? default(DateTimeOffset) : default(DateTimeOffset))
            .ThenBy(pair => ReviewService.SkillNames.Min(s =>
                _progress.TryGetItem(pair.Key, out var p) ? ReviewService.ConfidenceOf(p, s) : 0));

        foreach (var (key, item) in ordered)
        {
            _progress.TryGetItem(key, out var progress);
            // Read-only lookups only: never call ItemProgress.Skill() here, since
            // it would insert zero-score skills into live progress and force
            // the next review interval back to zero.
            var weakest = ReviewService.SkillNames
                .OrderBy(s => ReviewService.ConfidenceOf(progress, s))
                .First();

            var row = new ReviewRow
            {
                Key = key,
                Hanzi = item.Hanzi,
                Pinyin = item.Pinyin,
                English = item.English,
                SkillName = weakest,
                WeaknessText = $"{ShortSkill(weakest)} · {ReviewService.ConfidenceOf(progress, weakest)}/4",
                PlayCommand = new RelayCommand(_ =>
                {
                    if (!AudioService.HasFile(item.Audio))
                    {
                        _localNotice = "Narration is unavailable. The text is still shown here.";
                        RefreshNotice();
                        return;
                    }

                    _localNotice = "";
                    RefreshNotice();
                    _audio.Play(item.Audio);
                }),
                CorrectCommand = new RelayCommand(_ => AnswerRow(key, weakest, true)),
                WrongCommand = new RelayCommand(_ => AnswerRow(key, weakest, false))
            };
            Rows.Add(row);
        }

        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(SummaryText));
    }

    private static string ShortSkill(string skill) => skill switch
    {
        "Recognition" => "Recog",
        "Meaning" => "Mean",
        "Pinyin" => "Pin",
        _ => skill
    };

    private void AnswerRow(string key, string weakest, bool correct)
    {
        _review.Answer(key, Enum.Parse<Skill>(weakest), correct);
        // Answering saves through ProgressService; surface a failed save on the
        // shell and in this page's notice, then re-sort what is still due.
        _refreshStatus?.Invoke();
        _localNotice = "";
        RebuildRows();
        RefreshNotice();
    }
}

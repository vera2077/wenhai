using System.Collections.ObjectModel;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class LevelProgressRow
{
    public string Label { get; init; } = "";
    public string Text { get; init; } = "";
}

public sealed class ProgressViewModel : ObservableObject
{
    private readonly ContentService _content;
    private readonly ProgressService _progress;
    private readonly ReviewService _review;
    private readonly SettingsService _settings;

    public string MasteryText { get; private set; } = "";
    public string LevelText { get; private set; } = "";
    public string SkillText { get; private set; } = "";
    public string DueText { get; private set; } = "";

    private string _statusText = "";
    /// <summary>Visible load/save/reset notice; bound on the progress page.</summary>
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }

    public ObservableCollection<string> Recent { get; } = new();
    public bool HasRecent => Recent.Count > 0;
    public ObservableCollection<LevelProgressRow> Levels { get; } = new();

    /// <summary>Wired by MainViewModel so other pages refresh after a reset.</summary>
    public Action AfterReset { get; set; } = () => { };

    private bool _confirmReset;
    private string _resetNotice = "";
    private string _shellNotice = "";
    public string ResetLabel => _confirmReset ? "Confirm reset" : "Reset progress";
    public ICommand ResetCommand { get; }

    public ProgressViewModel(
        ContentService content,
        ProgressService progress,
        ReviewService review,
        SettingsService settings)
    {
        _content = content;
        _progress = progress;
        _review = review;
        _settings = settings;
        ResetCommand = new RelayCommand(_ =>
        {
            if (!_confirmReset)
            {
                _confirmReset = true;
                _resetNotice = "Press Confirm reset again to clear all recorded progress. A backup will be kept.";
                StatusText = ComposeStatus();
                OnPropertyChanged(nameof(ResetLabel));
                return;
            }

            _progress.Reset();
            _confirmReset = false;
            Refresh();
            _resetNotice = "Progress has been reset. A backup of your previous record was kept.";
            StatusText = ComposeStatus();
            AfterReset();
            OnPropertyChanged(nameof(ResetLabel));
        });
    }

    /// <summary>Used by the shell to surface a persistent setup failure.</summary>
    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        StatusText = ComposeStatus();
    }

    public void Refresh()
    {
        // A refresh is a fresh page view: never carry an armed or completed
        // reset message over from an earlier visit.
        _resetNotice = "";

        if (_confirmReset)
        {
            _confirmReset = false;
            OnPropertyChanged(nameof(ResetLabel));
        }

        var keys = _content.AllItemKeys.ToList();
        var introduced = keys.Where(k => _progress.TryGetItem(k, out var item) && item?.IntroducedAt != null).ToList();
        var mastered = _review.MasteredCount(keys);

        MasteryText = introduced.Count == 0 ? "0%" : $"{mastered * 100 / introduced.Count}%";
        LevelText = $"{introduced.Count} words introduced · {mastered} mastered";
        DueText = _review.Due(introduced).Count + " items due";
        StatusText = ComposeStatus();

        var lines = new List<string>();
        foreach (var skill in ReviewService.SkillNames)
        {
            var done = introduced.Count(k => _progress.TryGetItem(k, out var item) && ReviewService.ConfidenceOf(item, skill) >= 3);
            lines.Add($"{skill}: {done}/{introduced.Count}");
        }
        SkillText = string.Join("     ", lines);

        Levels.Clear();
        foreach (var level in _content.Curriculum.Levels)
        {
            var levelKeys = level.Units.SelectMany(u => u.Lessons)
                .SelectMany(l => l.Vocabulary.Select(v => l.Id + ":" + v.Id))
                .ToList();
            var levelIntroduced = levelKeys.Count(k => _progress.TryGetItem(k, out var item) && item?.IntroducedAt != null);
            var levelMastered = levelKeys.Count(k => _progress.TryGetItem(k, out var item) && item is not null && _review.IsMastered(item));
            Levels.Add(new LevelProgressRow
            {
                Label = level.Title,
                Text = $"{levelIntroduced} introduced · {levelMastered} mastered"
            });
        }

        Recent.Clear();
        foreach (var e in _progress.Data.Events.OrderByDescending(e => e.At).Take(12))
            Recent.Add($"{e.At.LocalDateTime:MMM d, HH:mm}   {e.Kind,-11} {Label(e.ItemKey)}");

        OnPropertyChanged(nameof(MasteryText));
        OnPropertyChanged(nameof(LevelText));
        OnPropertyChanged(nameof(SkillText));
        OnPropertyChanged(nameof(DueText));
        OnPropertyChanged(nameof(HasRecent));
    }

    private string ComposeStatus()
    {
        var issues = new[] { _resetNotice, _shellNotice, _content.LoadIssue, _progress.LoadIssue, _progress.SaveIssue, _settings.SaveIssue }
            .Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        return string.Join(" ", issues);
    }

    private string Label(string key)
        => _content.VocabByKey.TryGetValue(key, out var item) ? item.Hanzi : key.Split(':').Last();
}

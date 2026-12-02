using System.Collections.ObjectModel;
using ChineseLearningApp.Models;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class PathViewModel : ObservableObject
{
    private readonly ContentService _content;
    private readonly ProgressService _progress;
    private readonly ReviewService _review;
    private readonly SettingsService _settings;
    private readonly Action<Lesson> _openLesson;
    private readonly Action<Lesson> _openPractice;

    public ObservableCollection<Level> Levels { get; } = new();
    public ObservableCollection<Lesson> Lessons { get; } = new();

    private Level? _selectedLevel;
    public Level? SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            if (SetProperty(ref _selectedLevel, value)) RefreshLessons();
        }
    }

    private Lesson? _selectedLesson;
    public Lesson? SelectedLesson
    {
        get => _selectedLesson;
        set => SetProperty(ref _selectedLesson, value);
    }

    public string SummaryText { get; } =
        "A guided path from beginner to advanced, mapped to the official HSK 3.0 seven levels. " +
        "Progress is based on what you master — there are no daily streaks, deadlines, or penalties for taking a break.";

    public string MasteryText { get; private set; } = "";
    public string DueText { get; private set; } = "";

    private string _noticeText = "";
    /// <summary>Visible load/save notice; bind from the path page shell.</summary>
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    private string _shellNotice = "";

    public ICommand OpenLessonCommand { get; }
    public ICommand PracticeCommand { get; }

    public PathViewModel(
        ContentService content,
        ProgressService progress,
        ReviewService review,
        SettingsService settings,
        Action<Lesson> openLesson,
        Action<Lesson> openPractice)
    {
        _content = content;
        _progress = progress;
        _review = review;
        _settings = settings;
        _openLesson = openLesson;
        _openPractice = openPractice;

        OpenLessonCommand = new RelayCommand(_ =>
        {
            if (SelectedLesson != null) _openLesson(SelectedLesson);
        });
        PracticeCommand = new RelayCommand(_ =>
        {
            if (SelectedLesson != null) _openPractice(SelectedLesson);
        });
    }

    /// <summary>Used by the shell to surface a persistent setup failure.</summary>
    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        RefreshNotice();
    }

    private void RefreshNotice()
    {
        var issues = new[] { _shellNotice, _content.LoadIssue, _progress.LoadIssue, _progress.SaveIssue, _settings.SaveIssue }
            .Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        NoticeText = issues.Length == 0 ? "" : string.Join(" ", issues);
    }

    public void Refresh(bool keepSelection = false)
    {
        Levels.Clear();
        foreach (var level in _content.Curriculum.Levels) Levels.Add(level);

        if (SelectedLevel == null && Levels.Count > 0) SelectedLevel = Levels[0];
        else RefreshLessons(keepSelection);

        var keys = _content.AllItemKeys.ToList();
        var introduced = keys.Where(k => _progress.TryGetItem(k, out var item) && item?.IntroducedAt != null).ToList();
        var mastered = _review.MasteredCount(keys);

        MasteryText = introduced.Count == 0 ? "0% mastered" : $"{mastered * 100 / introduced.Count}% mastered";
        DueText = _review.Due(introduced).Count + " items due for review";
        OnPropertyChanged(nameof(MasteryText));
        OnPropertyChanged(nameof(DueText));

        RefreshNotice();
    }

    private void RefreshLessons(bool keepSelection = false)
    {
        Lessons.Clear();
        if (SelectedLevel == null) return;
        foreach (var lesson in SelectedLevel.Units.SelectMany(u => u.Lessons)) Lessons.Add(lesson);

        if (!keepSelection && Lessons.Count > 0) SelectedLesson = Lessons[0];
        else if (keepSelection && (SelectedLesson == null || !Lessons.Contains(SelectedLesson)))
            SelectedLesson = Lessons.FirstOrDefault();
    }
}

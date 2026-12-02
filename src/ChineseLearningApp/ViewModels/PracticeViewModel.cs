using System.Collections.ObjectModel;
using ChineseLearningApp.Models;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class PracticeViewModel : ObservableObject
{
    private readonly AudioService _audio;
    private readonly ReviewService _review;
    private readonly PracticeService _factory;
    private readonly ProgressService? _progress;
    private readonly Action? _navigatePath;
    private readonly ContentService? _content;
    private readonly SettingsService? _settings;
    private readonly Action? _refreshStatus;

    private const int MaxRequeues = 1;

    private int _index;
    private int _correctCount;
    private int _answered;
    private readonly Dictionary<PracticeQuestion, int> _requeues = new();

    public ObservableCollection<PracticeQuestion> Questions { get; } = new();

    public int Index
    {
        get => _index;
        private set => SetProperty(ref _index, value);
    }

    public PracticeQuestion? Current => Index < Questions.Count ? Questions[Index] : null;

    public string ProgressText
        => Questions.Count == 0 ? "" : $"Question {Math.Min(Index + 1, Questions.Count)} of {Questions.Count}";

    public string? Feedback { get; private set; }

    public bool IsComplete => Questions.Count == 0 || Index >= Questions.Count;

    public string CompletionText
    {
        get
        {
            if (!IsComplete) return "";
            if (Questions.Count == 0) return "Nothing to practice in this lesson yet.";
            var saveFailed = _progress != null && !string.IsNullOrWhiteSpace(_progress.SaveIssue);
            var saving = saveFailed
                ? " Your progress could not be saved; please try again later."
                : " Your progress is saved.";
            return $"Done — {_correctCount} correct out of {_answered} answered.{saving} There is no streak to maintain.";
        }
    }

    public bool CanAdvance => Feedback != null && !IsComplete;

    /// <summary>Binds to answer-option IsEnabled; goes false as soon as an answer is picked.</summary>
    public bool CanSelectOption => Feedback == null && !IsComplete;

    public bool CanListen => !string.IsNullOrWhiteSpace(Current?.Audio);

    private string _noticeText = "";
    /// <summary>Visible notice combining local, setup and save problems.</summary>
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    private string _localNotice = "";
    private string _shellNotice = "";

    public ICommand SelectOptionCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand PlayAudioCommand { get; }
    /// <summary>Local back-to-path command; no ElementName crossing required.</summary>
    public ICommand NavigatePathCommand { get; }

    public PracticeViewModel(
        AudioService audio,
        ReviewService review,
        PracticeService factory,
        ProgressService? progress = null,
        Action? navigatePath = null,
        ContentService? content = null,
        SettingsService? settings = null,
        Action? refreshStatus = null)
    {
        _audio = audio;
        _review = review;
        _factory = factory;
        _progress = progress;
        _navigatePath = navigatePath;
        _content = content;
        _settings = settings;
        _refreshStatus = refreshStatus;

        SelectOptionCommand = new RelayCommand(p => Answer(p as string));
        NextCommand = new RelayCommand(_ => Next());
        NavigatePathCommand = new RelayCommand(_ => _navigatePath?.Invoke());
        PlayAudioCommand = new RelayCommand(_ =>
        {
            var audio = Current?.Audio;
            if (string.IsNullOrWhiteSpace(audio)) return;

            if (!AudioService.HasFile(audio))
            {
                _localNotice = "Narration is unavailable. The text is still shown here.";
                RefreshNotice();
                return;
            }

            _localNotice = "";
            RefreshNotice();
            _audio.Play(audio);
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
        var issues = new[]
        {
            _localNotice,
            _shellNotice,
            _content?.LoadIssue,
            _progress?.LoadIssue,
            _progress?.SaveIssue,
            _settings?.SaveIssue
        }.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        NoticeText = string.Join(" ", issues);
    }

    public void Load(Lesson lesson)
    {
        Questions.Clear();
        foreach (var question in _factory.Build(lesson)) Questions.Add(question);
        Index = 0;
        _correctCount = 0;
        _answered = 0;
        _requeues.Clear();
        Feedback = null;
        _localNotice = Questions.Count == 0
            ? "This lesson has no usable practice questions yet. Try another lesson."
            : "";
        RefreshNotice();
        RaiseAll();
    }

    private void Answer(string? option)
    {
        var question = Current;
        if (question == null || option == null || !CanSelectOption) return;

        _localNotice = "";
        RefreshNotice();
        var correct = option == question.CorrectAnswer;
        _answered++;
        if (correct) _correctCount++;
        _review.Answer(question.ItemKey, question.Skill, correct);
        // ReviewService.Answer saves; the callback refreshes the shell and all
        // page notices so a save failure is never silently dropped.
        _refreshStatus?.Invoke();
        RefreshNotice();

        var requeued = false;
        if (!correct && _requeues.GetValueOrDefault(question) < MaxRequeues)
        {
            var copy = ShuffledCopy(question);
            _requeues[copy] = _requeues.GetValueOrDefault(question) + 1;
            Questions.Add(copy);
            requeued = true;
        }

        Feedback = (correct ? "Correct. " : "Not quite. ") + question.Explanation
                   + (requeued ? "  We will come back to this one later in this session." : "");
        OnPropertyChanged(nameof(Feedback));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(CompletionText));
        OnPropertyChanged(nameof(CanAdvance));
        OnPropertyChanged(nameof(CanSelectOption));
        OnPropertyChanged(nameof(CanListen));
    }

    private static PracticeQuestion ShuffledCopy(PracticeQuestion source)
        => new()
        {
            ItemKey = source.ItemKey,
            Skill = source.Skill,
            Prompt = source.Prompt,
            Subtext = source.Subtext,
            Options = source.Options.OrderBy(_ => Guid.NewGuid()).ToList(),
            CorrectAnswer = source.CorrectAnswer,
            Explanation = source.Explanation,
            Audio = source.Audio
        };

    private void Next()
    {
        if (Feedback == null) return;
        Feedback = null;
        _localNotice = "";
        RefreshNotice();
        Index++;
        RaiseAll();
    }

    private void RaiseAll()
    {
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(Feedback));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(CompletionText));
        OnPropertyChanged(nameof(CanAdvance));
        OnPropertyChanged(nameof(CanSelectOption));
        OnPropertyChanged(nameof(CanListen));
    }
}

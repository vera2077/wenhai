using System.Collections.ObjectModel;
using ChineseLearningApp.Models;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class LectureViewModel : ObservableObject
{
    private readonly AudioService _audio;
    private readonly Action<Lesson> _goToPractice;
    private readonly Action? _navigatePath;
    private readonly ContentService? _content;
    private readonly ProgressService? _progress;
    private readonly SettingsService? _settings;

    public ObservableCollection<LectureBlock> Blocks { get; } = new();

    private Lesson? _lesson;
    public Lesson? Lesson
    {
        get => _lesson;
        private set => SetProperty(ref _lesson, value);
    }

    private LectureBlock? _selectedBlock;
    public LectureBlock? SelectedBlock
    {
        get => _selectedBlock;
        set => SetProperty(ref _selectedBlock, value);
    }

    private bool _showPinyin = true;
    public bool ShowPinyin
    {
        get => _showPinyin;
        set
        {
            if (SetProperty(ref _showPinyin, value))
                foreach (var block in Blocks) block.PinyinVisible = value;
        }
    }

    public ICommand PlayBlockCommand { get; }
    public ICommand PlayAllCommand { get; }
    public ICommand PlayPauseCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand GoToPracticeCommand { get; }
    /// <summary>Header navigation back to the path; bound by the lecture shell.</summary>
    public ICommand NavigatePathCommand { get; }

    public double[] Rates { get; } = { 0.75, 1.0 };

    private double _rate;
    public double Rate
    {
        get => _rate;
        set
        {
            if (SetProperty(ref _rate, value)) _audio.SetRate(value);
        }
    }

    private string _playPauseLabel = "Play all";
    public string PlayPauseLabel
    {
        get => _playPauseLabel;
        private set => SetProperty(ref _playPauseLabel, value);
    }

    private string _noticeText = "";
    public string NoticeText
    {
        get => _noticeText;
        private set => SetProperty(ref _noticeText, value);
    }

    private string _localNotice = "";
    private string _shellNotice = "";

    public LectureViewModel(
        AudioService audio,
        Action<Lesson> goToPractice,
        bool showPinyin = true,
        ContentService? content = null,
        ProgressService? progress = null,
        SettingsService? settings = null,
        Action? navigatePath = null)
    {
        _audio = audio;
        _goToPractice = goToPractice;
        _navigatePath = navigatePath;
        _showPinyin = showPinyin;
        _rate = audio.Rate;
        _content = content;
        _progress = progress;
        _settings = settings;

        PlayBlockCommand = new RelayCommand(p =>
        {
            if (p is LectureBlock block)
            {
                SelectedBlock = block;
                if (!AudioService.HasFile(block.Audio))
                {
                    _localNotice = "Narration is unavailable for this block. The text is still shown here.";
                    RefreshNotice();
                    return;
                }
                _localNotice = "";
                RefreshNotice();
                _audio.Play(block.Audio);
            }
        });
        PlayAllCommand = new RelayCommand(_ =>
        {
            var missing = Blocks.Count(b => !AudioService.HasFile(b.Audio));
            _localNotice = missing == 0
                ? ""
                : $"{missing} narration file(s) are unavailable. The text is still shown here.";
            RefreshNotice();
            var segments = Blocks
                .Where(b => AudioService.HasFile(b.Audio))
                .Select(b => new AudioSegment(b.Audio, b.Id))
                .ToList();
            SelectedBlock = Blocks.FirstOrDefault();
            _audio.PlaySequence(segments);
        });
        PlayPauseCommand = new RelayCommand(_ =>
        {
            if (_audio.IsStopped || !_audio.HasTrack) PlayAllCommand.Execute(null);
            else if (_audio.IsPaused) _audio.Resume();
            else _audio.Pause();
        });
        StopCommand = new RelayCommand(_ => _audio.Stop());
        GoToPracticeCommand = new RelayCommand(_ =>
        {
            if (Lesson != null) _goToPractice(Lesson);
        });
        NavigatePathCommand = new RelayCommand(_ => _navigatePath?.Invoke());

        _audio.SegmentChanged += OnSegmentChanged;
        _audio.StateChanged += OnAudioStateChanged;
        OnAudioStateChanged(this, EventArgs.Empty);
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

    private void OnAudioStateChanged(object? sender, EventArgs e)
        => PlayPauseLabel = _audio.IsPaused ? "Resume"
            : _audio.HasTrack && !_audio.IsStopped ? "Pause"
            : "Play all";

    private void OnSegmentChanged(object? sender, string tag)
    {
        var block = Blocks.FirstOrDefault(b => b.Id == tag);
        if (block != null) SelectedBlock = block;
    }

    public void Load(Lesson lesson)
    {
        Lesson = lesson;
        Blocks.Clear();
        foreach (var block in lesson.Lecture)
        {
            block.PinyinVisible = ShowPinyin;
            Blocks.Add(block);
        }
        SelectedBlock = Blocks.FirstOrDefault();
        var missing = Blocks.Count(b => !AudioService.HasFile(b.Audio));
        _localNotice = missing == 0
            ? ""
            : $"{missing} narration file(s) are unavailable. The text is still shown here.";
        RefreshNotice();
    }
}

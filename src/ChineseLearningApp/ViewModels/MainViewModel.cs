using ChineseLearningApp.Models;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService = new();

    public ContentService Content { get; }
    public ProgressService Progress { get; }
    public ReviewService Review { get; }
    public AudioService Audio { get; }
    public DictionaryService Dictionary { get; }
    public SavedWordsService SavedWords { get; }
    public AppSettings Settings { get; }

    public PathViewModel Path { get; }
    public LectureViewModel Lecture { get; }
    public PracticeViewModel Practice { get; }
    public ReviewViewModel ReviewPage { get; }
    public ProgressViewModel ProgressPage { get; }
    public DictionaryViewModel DictionaryPage { get; }
    public WordListViewModel WordListPage { get; }
    public SavedWordsViewModel SavedWordsPage { get; }
    public SettingsViewModel SettingsPage { get; }
    public AboutViewModel AboutPage { get; }

    private object _current = new();
    public object Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    private bool _showPath = true;
    public bool ShowPath { get => _showPath; private set => SetProperty(ref _showPath, value); }

    private bool _showLecture;
    public bool ShowLecture { get => _showLecture; private set => SetProperty(ref _showLecture, value); }

    private bool _showPractice;
    public bool ShowPractice { get => _showPractice; private set => SetProperty(ref _showPractice, value); }

    private bool _showReview;
    public bool ShowReview { get => _showReview; private set => SetProperty(ref _showReview, value); }

    private bool _showProgress;
    public bool ShowProgress { get => _showProgress; private set => SetProperty(ref _showProgress, value); }

    private bool _showDictionary;
    public bool ShowDictionary { get => _showDictionary; private set => SetProperty(ref _showDictionary, value); }
    private bool _showWordList;
    public bool ShowWordList { get => _showWordList; private set => SetProperty(ref _showWordList, value); }
    private bool _showSavedWords;
    public bool ShowSavedWords { get => _showSavedWords; private set => SetProperty(ref _showSavedWords, value); }
    private bool _showSettings;
    public bool ShowSettings { get => _showSettings; private set => SetProperty(ref _showSettings, value); }
    private bool _showAbout;
    public bool ShowAbout { get => _showAbout; private set => SetProperty(ref _showAbout, value); }

    // Active flags for the separate navigation lane.
    private bool _isPathActive;
    public bool IsPathActive { get => _isPathActive; private set => SetProperty(ref _isPathActive, value); }

    private bool _isReviewActive;
    public bool IsReviewActive { get => _isReviewActive; private set => SetProperty(ref _isReviewActive, value); }

    private bool _isProgressActive;
    public bool IsProgressActive { get => _isProgressActive; private set => SetProperty(ref _isProgressActive, value); }

    private bool _isDictionaryActive;
    public bool IsDictionaryActive { get => _isDictionaryActive; private set => SetProperty(ref _isDictionaryActive, value); }
    private bool _isWordListActive;
    public bool IsWordListActive { get => _isWordListActive; private set => SetProperty(ref _isWordListActive, value); }
    private bool _isSavedWordsActive;
    public bool IsSavedWordsActive { get => _isSavedWordsActive; private set => SetProperty(ref _isSavedWordsActive, value); }
    private bool _isSettingsActive;
    public bool IsSettingsActive { get => _isSettingsActive; private set => SetProperty(ref _isSettingsActive, value); }
    private bool _isAboutActive;
    public bool IsAboutActive { get => _isAboutActive; private set => SetProperty(ref _isAboutActive, value); }

    private bool _isLectureActive;
    public bool IsLectureActive { get => _isLectureActive; private set => SetProperty(ref _isLectureActive, value); }

    private bool _isPracticeActive;
    public bool IsPracticeActive { get => _isPracticeActive; private set => SetProperty(ref _isPracticeActive, value); }

    // The Path rail also represents the lecture and practice sessions reached
    // from it, so it stays highlighted while either is open.
    private bool _isPathSectionActive;
    public bool IsPathSectionActive { get => _isPathSectionActive; private set => SetProperty(ref _isPathSectionActive, value); }

    private string _statusText = "";
    /// <summary>Visible shell notice for setup and save problems.</summary>
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }

    private string _initNotice = "";
    /// <summary>Persistent setup notice. Navigation and page refreshes never clear it.</summary>
    public string InitializationNotice { get => _initNotice; private set => SetProperty(ref _initNotice, value); }

    public ICommand NavigatePathCommand { get; }
    public ICommand NavigateReviewCommand { get; }
    public ICommand NavigateProgressCommand { get; }
    public ICommand NavigateDictionaryCommand { get; }
    public ICommand NavigateWordListCommand { get; }
    public ICommand NavigateSavedWordsCommand { get; }
    public ICommand NavigateSettingsCommand { get; }
    public ICommand NavigateAboutCommand { get; }

    public MainViewModel()
    {
        Settings = _settingsService.Load();
        Content = new ContentService();
        Progress = new ProgressService();
        Review = new ReviewService(Progress);
        Audio = new AudioService(Settings.Rate);
        Dictionary = new DictionaryService();
        SavedWords = new SavedWordsService();

        Path = new PathViewModel(Content, Progress, Review, _settingsService, OpenLesson, OpenPractice);
        Lecture = new LectureViewModel(
            Audio, OpenPractice, Settings.ShowPinyin, Content, Progress, _settingsService, NavigatePath);
        Practice = new PracticeViewModel(
            Audio, Review, new PracticeService(), Progress, NavigatePath, Content, _settingsService, RefreshStatus);
        ReviewPage = new ReviewViewModel(Content, Progress, Review, Audio, _settingsService, RefreshStatus);
        ProgressPage = new ProgressViewModel(Content, Progress, Review, _settingsService);
        DictionaryPage = new DictionaryViewModel(Dictionary, Content, _settingsService);
        WordListPage = new WordListViewModel(Dictionary, SavedWords, Content);
        SavedWordsPage = new SavedWordsViewModel(SavedWords);
        SettingsPage = new SettingsViewModel(_settingsService, rate => Lecture.Rate = rate, pinyin => Lecture.ShowPinyin = pinyin);
        AboutPage = new AboutViewModel();

        ProgressPage.AfterReset = () =>
        {
            Path.Refresh();
            ReviewPage.Refresh();
        };

        NavigatePathCommand = new RelayCommand(_ => NavigatePath());
        NavigateReviewCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            ReviewPage.Refresh();
            GoTo(ReviewPage, review: true);
        });
        NavigateProgressCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            ProgressPage.Refresh();
            GoTo(ProgressPage, progress: true);
        });
        NavigateDictionaryCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            GoTo(DictionaryPage, dictionary: true);
        });

        NavigateWordListCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            WordListPage.Build();
            GoTo(WordListPage, wordList: true);
        });
        NavigateSavedWordsCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            SavedWordsPage.Refresh();
            GoTo(SavedWordsPage, savedWords: true);
        });
        NavigateSettingsCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            GoTo(SettingsPage, settings: true);
        });
        NavigateAboutCommand = new RelayCommand(_ =>
        {
            Audio.Stop();
            GoTo(AboutPage, about: true);
        });

        GoTo(Path, path: true);
    }

    public async Task InitializeAsync()
    {
        await Content.LoadAsync();
        Progress.Load();

        // A failed content load yields an empty curriculum. Pruning against it
        // would delete every saved item and overwrite progress.json.
        if (string.IsNullOrEmpty(Content.LoadIssue))
            Progress.Prune(Content.AllItemKeys);

        // Words are introduced only when the user actually opens a lesson or
        // starts its practice. A fresh install must not pre-mark lesson 1.
        Path.Refresh();
        ReviewPage.Refresh();
        ProgressPage.Refresh();
        SavedWords.Load();
        DictionaryPage.Build();
        WordListPage.Build();
        SavedWordsPage.Refresh();
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var issues = new[]
        {
            _initNotice,
            Content.LoadIssue,
            Progress.LoadIssue,
            Progress.SaveIssue,
            _settingsService.SaveIssue
        }.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        StatusText = issues.Length == 0 ? "" : string.Join(" ", issues);

        // Push the persistent notice into each page. SetNotice recomposes the
        // page notice with the current load/save issues, so a failed save is
        // visible on every page and the setup notice survives navigation.
        Path.SetNotice(_initNotice);
        Lecture.SetNotice(_initNotice);
        Practice.SetNotice(_initNotice);
        ReviewPage.SetNotice(_initNotice);
        ProgressPage.SetNotice(_initNotice);
        DictionaryPage.SetNotice(_initNotice);
        WordListPage.SetNotice(_initNotice);
        SavedWordsPage.SetNotice(_initNotice);
        SettingsPage.SetNotice(_initNotice);
        AboutPage.SetNotice(_initNotice);
    }

    /// <summary>Called by the window when setup throws; logs are written by the window.</summary>
    public void ReportInitializationFailure(Exception ex)
    {
        InitializationNotice = "Setup did not finish. Some content may be unavailable. (" + ex.GetType().Name + ")";
        RefreshStatus();
    }

    public void SaveWindowSize(int width, int height)
    {
        if (width < 600 || height < 400) return;
        Settings.WindowWidth = Math.Clamp(width, 600, 3840);
        Settings.WindowHeight = Math.Clamp(height, 400, 2160);
        _settingsService.Save(Settings);
        RefreshStatus();
    }

    public void SavePreferences()
    {
        SettingsPage.FlushPending();
        Settings.Rate = Lecture.Rate;
        Settings.ShowPinyin = Lecture.ShowPinyin;
        _settingsService.Save(Settings);
        RefreshStatus();
    }

    private void NavigatePath()
    {
        Audio.Stop();
        // keepSelection: returning to the path must not clear the chosen level/lesson.
        Path.Refresh(keepSelection: true);
        GoTo(Path, path: true);
    }

    private void OpenLesson(Lesson lesson)
    {
        Audio.Stop();
        Progress.Introduce(lesson.Vocabulary.Select(v => lesson.Id + ":" + v.Id));
        Lecture.Load(lesson);
        RefreshStatus();
        GoTo(Lecture, lecture: true);
    }

    private void OpenPractice(Lesson lesson)
    {
        Audio.Stop();
        Progress.Introduce(lesson.Vocabulary.Select(v => lesson.Id + ":" + v.Id));
        Practice.Load(lesson);
        RefreshStatus();
        GoTo(Practice, practice: true);
    }

    private void GoTo(
        object page,
        bool path = false,
        bool lecture = false,
        bool practice = false,
        bool review = false,
        bool progress = false,
        bool dictionary = false,
        bool wordList = false,
        bool savedWords = false,
        bool settings = false,
        bool about = false)
    {
        Current = page;
        ShowPath = path;
        ShowLecture = lecture;
        ShowPractice = practice;
        ShowReview = review;
        ShowProgress = progress;
        ShowDictionary = dictionary;
        ShowWordList = wordList;
        ShowSavedWords = savedWords;
        ShowSettings = settings;
        ShowAbout = about;

        IsPathActive = path;
        IsPathSectionActive = path || lecture || practice;
        IsLectureActive = lecture;
        IsPracticeActive = practice;
        IsReviewActive = review;
        IsProgressActive = progress;
        IsDictionaryActive = dictionary;
        IsWordListActive = wordList;
        IsSavedWordsActive = savedWords;
        IsSettingsActive = settings;
        IsAboutActive = about;
    }
}

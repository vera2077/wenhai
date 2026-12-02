using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<double> _setRate;
    private readonly Action<bool> _setPinyin;
    private AppSettings _current;

    private string _shellNotice = "";
    private string _actionNotice = "";

    public SettingsViewModel(SettingsService settings, Action<double> setRate, Action<bool> setPinyin)
    {
        _settings = settings;
        _setRate = setRate;
        _setPinyin = setPinyin;
        _current = settings.Load();

        _rate = _current.Rate;
        _showPinyin = _current.ShowPinyin;
        SaveCommand = new RelayCommand(_ => Save());
    }

    public double[] Rates { get; } = { 0.75, 1.0 };

    private double _rate;
    public double Rate
    {
        get => _rate;
        set { if (SetProperty(ref _rate, value)) OnPropertyChanged(nameof(HasUnsavedChanges)); }
    }

    private bool _showPinyin;
    public bool ShowPinyin
    {
        get => _showPinyin;
        set { if (SetProperty(ref _showPinyin, value)) OnPropertyChanged(nameof(HasUnsavedChanges)); }
    }

    /// <summary>True when page edits have not been applied by Save yet.</summary>
    public bool HasUnsavedChanges =>
        !Rate.Equals(_current.Rate) || ShowPinyin != _current.ShowPinyin;

    public ICommand SaveCommand { get; }

    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        _actionNotice = "";
        ComposeNotice();
    }

    private void Save()
    {
        var fresh = _settings.Load();
        _settings.Save(new AppSettings
        {
            Version = 1,
            Rate = Rate,
            ShowPinyin = ShowPinyin,
            WindowWidth = fresh.WindowWidth,
            WindowHeight = fresh.WindowHeight
        });
        _setRate(Rate);
        _setPinyin(ShowPinyin);
        _current = new AppSettings { Rate = Rate, ShowPinyin = ShowPinyin };
        _actionNotice = _settings.SaveIssue.Length == 0 ? "Preferences saved." : "";
        OnPropertyChanged(nameof(HasUnsavedChanges));
        ComposeNotice();
    }

    /// <summary>Applies pending page edits on close so a missed Save does not lose them.</summary>
    public void FlushPending()
    {
        if (HasUnsavedChanges) Save();
    }

    private void ComposeNotice()
    {
        var parts = new[] { _shellNotice, _actionNotice, _settings.SaveIssue }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToArray();
        NoticeText = parts.Length == 0 ? "" : string.Join(" ", parts);
    }
}

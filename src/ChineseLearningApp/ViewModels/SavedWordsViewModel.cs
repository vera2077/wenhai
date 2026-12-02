using System.Collections.ObjectModel;
using ChineseLearningApp.Services;

namespace ChineseLearningApp.ViewModels;

public sealed class SavedWordsViewModel : ObservableObject
{
    private readonly SavedWordsService _saved;
    private string _shellNotice = "";

    public SavedWordsViewModel(SavedWordsService saved)
    {
        _saved = saved;
        RemoveCommand = new RelayCommand(p => Remove(p as string));
    }

    public ObservableCollection<SavedWord> Words => _saved.Words;

    private string _summaryText = "";
    public string SummaryText { get => _summaryText; private set => SetProperty(ref _summaryText, value); }

    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    public ICommand RemoveCommand { get; }

    public void Refresh()
    {
        SummaryText = _saved.Count + " saved words. Saved on this device only.";
        ComposeNotice();
    }

    public void SetNotice(string message)
    {
        _shellNotice = message ?? "";
        ComposeNotice();
    }

    private void Remove(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        _saved.Remove(key);
        Refresh();
    }

    private void ComposeNotice()
    {
        var parts = new[] { _shellNotice, _saved.SaveIssue }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToArray();
        NoticeText = parts.Length == 0 ? "" : string.Join(" ", parts);
    }
}

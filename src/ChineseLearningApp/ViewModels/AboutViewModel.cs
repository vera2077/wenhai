namespace ChineseLearningApp.ViewModels;

public sealed class AboutViewModel : ObservableObject
{
    private string _noticeText = "";
    public string NoticeText { get => _noticeText; private set => SetProperty(ref _noticeText, value); }

    public void SetNotice(string message) => NoticeText = message ?? "";
}

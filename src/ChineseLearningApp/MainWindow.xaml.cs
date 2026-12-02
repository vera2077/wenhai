using ChineseLearningApp.ViewModels;
using Microsoft.UI.Xaml;

namespace ChineseLearningApp;

public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; } = new();
    private bool _initialized;

    public MainWindow()
    {
        try
        {
            InitializeComponent();
            ApplyWindowChrome();
            var (width, height) = ClampToWorkArea(
                ViewModel.Settings.WindowWidth, ViewModel.Settings.WindowHeight);
            AppWindow.Resize(new Windows.Graphics.SizeInt32(width, height));
            Root.DataContext = ViewModel;
            Root.SizeChanged += (_, e) =>
            {
                SidebarPanel.Width = e.NewSize.Width < 900 ? 140 : 180;
            };
            SidebarPanel.Width = AppWindow.Size.Width < 900 ? 140 : 180;
            AppWindow.Closing += (_, _) =>
            {
                var size = AppWindow.Size;
                ViewModel.SaveWindowSize(size.Width, size.Height);
                ViewModel.SavePreferences();
                ViewModel.Audio.Dispose();
                ViewModel.DictionaryPage.Dispose();
            };
            Root.Loaded += async (_, _) =>
            {
                if (_initialized) return;
                _initialized = true;
                try
                {
                    // Await on the UI thread. The previous ContinueWith(TaskScheduler.Default)
                    // let InitializeAsync resume on a threadpool thread and mutate UI-bound
                    // collections/dictionaries off the UI thread.
                    await ViewModel.InitializeAsync();
                }
                catch (Exception ex)
                {
                    Diagnostics.Log(ex, "initialize");
                    ViewModel.ReportInitializationFailure(ex);
                }
            };
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "main-window");
            throw;
        }
    }

    /// <summary>
    /// Makes the system title bar match the app's dark theme and applies the
    /// bundled app icon. Failures are logged but never prevent the app opening.
    /// </summary>
    private void ApplyWindowChrome()
    {
        try
        {
            var bar = AppWindow.TitleBar;
            var black = Windows.UI.Color.FromArgb(255, 0, 0, 0);
            var white = Windows.UI.Color.FromArgb(255, 255, 255, 255);
            bar.BackgroundColor = black;
            bar.ButtonBackgroundColor = black;
            bar.ButtonForegroundColor = white;
            bar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(255, 45, 45, 45);
            bar.ButtonHoverForegroundColor = white;
            bar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(255, 25, 25, 25);
            bar.ButtonPressedForegroundColor = white;
            bar.ButtonInactiveBackgroundColor = Windows.UI.Color.FromArgb(255, 20, 20, 20);
            bar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 150, 150, 150);
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "title-bar");
        }

        try
        {
            var icon = System.IO.Path.Combine(
                AppContext.BaseDirectory, "Assets", "app-icon.ico");
            if (System.IO.File.Exists(icon))
            {
                AppWindow.SetIcon(icon);
            }
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "app-icon");
        }
    }

    /// <summary>
    /// Keeps a restored size inside the display that owns this window. If the
    /// display cannot be queried, fall back to a 3840x2160 maximum.
    /// </summary>
    private (int Width, int Height) ClampToWorkArea(int width, int height)
    {
        int maxWidth = 3840;
        int maxHeight = 2160;
        try
        {
            var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(
                AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
            if (area != null && area.WorkArea.Width >= 600 && area.WorkArea.Height >= 400)
            {
                maxWidth = area.WorkArea.Width;
                maxHeight = area.WorkArea.Height;
            }
        }
        catch (Exception ex)
        {
            Diagnostics.Log(ex, "display-area");
        }

        return (
            Math.Clamp(width, 600, Math.Max(600, maxWidth)),
            Math.Clamp(height, 400, Math.Max(400, maxHeight)));
    }
}

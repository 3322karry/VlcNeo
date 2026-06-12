using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using VlcNeo.Services;
using VlcNeo.Views;
using Windows.Graphics;

namespace VlcNeo;

public sealed partial class MainWindow : Window
{
    private bool _navigated;

    public MainWindow()
    {
        InitializeComponent();

        Title = "vlc-neo";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // Window size
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        appWindow.Resize(new SizeInt32(1280, 780));

        // 窗口居中显示
        var displayArea = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(windowId, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (displayArea != null)
        {
            var centerX = (displayArea.WorkArea.Width - 1280) / 2;
            var centerY = (displayArea.WorkArea.Height - 780) / 2;
            appWindow.Move(new PointInt32(centerX, centerY));
        }

        // Set window icon
        var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "window.ico");
        if (System.IO.File.Exists(iconPath))
        {
            appWindow.SetIcon(iconPath);
        }

        // Apply saved settings
        var settings = App.Services.GetService(typeof(ISettingsService)) as ISettingsService;
        if (settings != null)
        {
            ApplyTheme(settings.AppTheme);
            ApplyBackground(settings.BackgroundImagePath);
        }

        // 延迟导航：先让窗口显示，再创建页面（避免阻塞 UI 线程）
        // 使用 DispatcherQueue 推迟到下一消息循环，确保窗口先渲染
        var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        dispatcher.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (!_navigated)
            {
                _navigated = true;
                RootFrame.Navigate(typeof(ShellPage));
            }
        });
    }

    private void ApplyTheme(ElementTheme theme)
    {
        if (Content is FrameworkElement root)
            root.RequestedTheme = theme;
    }

    private void ApplyBackground(string? path)
    {
        // Background is handled by ShellPage
    }
}

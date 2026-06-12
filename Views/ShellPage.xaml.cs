using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using VlcNeo.Services;

namespace VlcNeo.Views;

public sealed partial class ShellPage : Page
{
    private readonly IThemeService _theme;
    private bool _initialNavigated;

    public ShellPage()
    {
        InitializeComponent();
        _theme = App.Services.GetService(typeof(IThemeService)) as IThemeService
            ?? throw new InvalidOperationException();

        _theme.BackgroundImageChanged += (_, path) => UpdateBackground(path);
        UpdateBackground(_theme.BackgroundImagePath);

        NavView.SelectedItem = NavView.MenuItems[0];

        // 延迟初始导航，避免阻塞 UI 线程
        // 使用 Loaded 事件，并确保只执行一次
        this.Loaded += (_, _) =>
        {
            if (_initialNavigated) return;
            _initialNavigated = true;
            ContentFrame.Navigate(typeof(MainPage));
        };
    }

    private void UpdateBackground(string? path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            BackgroundImage.Source = new BitmapImage(new Uri(path));
            BackgroundImage.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
        }
        else
        {
            BackgroundImage.Source = null;
            BackgroundImage.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            ContentFrame.Navigate(typeof(SettingsPage));
            return;
        }

        var item = args.SelectedItem as NavigationViewItem;
        if (item?.Tag is string tag)
        {
            Type? pageType = tag switch
            {
                "player" => typeof(MainPage),
                "playlist" => typeof(PlaylistPage),
                "tools" => typeof(ToolsPage),
                _ => null
            };
            if (pageType != null)
                ContentFrame.Navigate(pageType);
        }
    }
}

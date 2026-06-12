using Microsoft.UI.Xaml;

namespace VlcNeo.Services;

public interface IThemeService
{
    ElementTheme CurrentTheme { get; }
    string AccentColor { get; }
    string? BackgroundImagePath { get; }
    void SetTheme(ElementTheme theme);
    void SetAccentColor(string hexColor);
    void SetBackgroundImage(string? path);
    event EventHandler<string> AccentColorChanged;
    event EventHandler<string?> BackgroundImageChanged;
}

public class ThemeService : IThemeService
{
    private readonly ISettingsService _settings;

    public ElementTheme CurrentTheme { get; private set; } = ElementTheme.Default;
    public string AccentColor { get; private set; } = "#FF8800";
    public string? BackgroundImagePath { get; private set; }

    public event EventHandler<string>? AccentColorChanged;
    public event EventHandler<string?>? BackgroundImageChanged;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings;
        var s = _settings.LoadSettings();
        CurrentTheme = s.AppTheme;
        AccentColor = s.AccentColor;
        BackgroundImagePath = s.BackgroundImagePath;
    }

    public void SetTheme(ElementTheme theme)
    {
        CurrentTheme = theme;
        if (App.MainWindow?.Content is FrameworkElement root)
            root.RequestedTheme = theme;
        var s = _settings.LoadSettings();
        s.AppTheme = theme;
        _settings.SaveSettings(s);
    }

    public void SetAccentColor(string hexColor)
    {
        AccentColor = hexColor;
        AccentColorChanged?.Invoke(this, hexColor);
        var s = _settings.LoadSettings();
        s.AccentColor = hexColor;
        _settings.SaveSettings(s);
    }

    public void SetBackgroundImage(string? path)
    {
        BackgroundImagePath = path;
        BackgroundImageChanged?.Invoke(this, path);
        var s = _settings.LoadSettings();
        s.BackgroundImagePath = path;
        _settings.SaveSettings(s);
    }
}

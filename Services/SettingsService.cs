using Newtonsoft.Json;
using VlcNeo.Models;

namespace VlcNeo.Services;

public interface ISettingsService
{
    AppSettings LoadSettings();
    void SaveSettings(AppSettings settings);
    string SettingsFilePath { get; }
    Microsoft.UI.Xaml.ElementTheme AppTheme { get; }
    string? BackgroundImagePath { get; }
}

public class SettingsService : ISettingsService
{
    private AppSettings? _cached;

    public string SettingsFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "VlcNeo", "settings.json");

    public Microsoft.UI.Xaml.ElementTheme AppTheme => LoadSettings().AppTheme;
    public string? BackgroundImagePath => LoadSettings().BackgroundImagePath;

    public AppSettings LoadSettings()
    {
        if (_cached != null) return _cached;
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                _cached = JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
            }
            else
            {
                _cached = new AppSettings();
            }
        }
        catch
        {
            _cached = new AppSettings();
        }
        return _cached;
    }

    public void SaveSettings(AppSettings settings)
    {
        _cached = settings;
        try
        {
            var dir = Path.GetDirectoryName(SettingsFilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsFilePath, JsonConvert.SerializeObject(settings, Formatting.Indented));
        }
        catch { /* ignore save error */ }
    }
}

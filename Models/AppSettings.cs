namespace VlcNeo.Models;

public class AppSettings
{
    public string ThemeName { get; set; } = "Default";
    public string AccentColor { get; set; } = "#FF8800";
    public string? BackgroundImagePath { get; set; }
    public Microsoft.UI.Xaml.ElementTheme AppTheme { get; set; } = Microsoft.UI.Xaml.ElementTheme.Default;
    public double Volume { get; set; } = 100;
    public bool RememberPosition { get; set; } = true;
    public bool AutoPlayNext { get; set; } = true;
    public string FFmpegPath { get; set; } = "ffmpeg";
    public string LastOpenFolder { get; set; } = string.Empty;
    public bool HardwareDecoding { get; set; } = true;
    public int AudioDelay { get; set; } = 0;
    public int SubtitleDelay { get; set; } = 0;
    public float PlaybackRate { get; set; } = 1.0f;

    /// <summary>用户自定义快捷键列表（如果为空则使用默认值）</summary>
    public List<HotkeyBinding> Hotkeys { get; set; } = new();

    /// <summary>获取有效的快捷键列表（优先用户自定义，回退到默认）</summary>
    public List<HotkeyBinding> GetEffectiveHotkeys()
    {
        if (Hotkeys.Count > 0) return Hotkeys;
        return DefaultHotkeys.GetAll();
    }
}

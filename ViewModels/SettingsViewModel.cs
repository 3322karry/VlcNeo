using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VlcNeo.Models;
using VlcNeo.Services;

namespace VlcNeo.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly IFFmpegService _ffmpeg;
    private readonly IFFmpegDownloadService _ffmpegDownload;

    [ObservableProperty] private ElementTheme _appTheme;
    [ObservableProperty] private string _accentColor = "#FF8800";
    [ObservableProperty] private string? _backgroundImagePath;
    [ObservableProperty] private double _volume = 100;
    [ObservableProperty] private bool _hardwareDecoding = true;
    [ObservableProperty] private bool _autoPlayNext = true;
    [ObservableProperty] private bool _rememberPosition = true;
    [ObservableProperty] private string _ffmpegPath = "ffmpeg";
    [ObservableProperty] private bool _ffmpegAvailable;
    [ObservableProperty] private string _ffmpegStatus = "检测中…";

    // 快捷键
    [ObservableProperty] private ObservableCollection<HotkeyBinding> _hotkeys = new();
    [ObservableProperty] private HotkeyBinding? _selectedHotkey;

    // FFmpeg 下载
    [ObservableProperty] private bool _isDownloadingFFmpeg;
    [ObservableProperty] private double _ffmpegDownloadProgress;
    [ObservableProperty] private string _ffmpegDownloadStatus = "";

    // FFmpeg 状态（供 x:Bind OneWay）
    [ObservableProperty] private InfoBarSeverity _ffmpegSeverity = InfoBarSeverity.Warning;
    [ObservableProperty] private bool _isFFmpegDownloadEnabled = true;

    public SettingsViewModel(IThemeService theme, ISettingsService settings,
        IFFmpegService ffmpeg, IFFmpegDownloadService ffmpegDownload)
    {
        _theme = theme;
        _settings = settings;
        _ffmpeg = ffmpeg;
        _ffmpegDownload = ffmpegDownload;

        var s = _settings.LoadSettings();
        AppTheme = s.AppTheme;
        AccentColor = s.AccentColor;
        BackgroundImagePath = s.BackgroundImagePath;
        Volume = s.Volume;
        HardwareDecoding = s.HardwareDecoding;
        AutoPlayNext = s.AutoPlayNext;
        RememberPosition = s.RememberPosition;
        FfmpegPath = s.FFmpegPath;

        // 加载快捷键
        Hotkeys = new ObservableCollection<HotkeyBinding>(s.GetEffectiveHotkeys());

        CheckFFmpeg();

        // 订阅下载进度
        _ffmpegDownload.ProgressChanged += OnDownloadProgressChanged;
    }

    private void OnDownloadProgressChanged()
    {
        IsDownloadingFFmpeg = _ffmpegDownload.IsDownloading;
        FfmpegDownloadProgress = _ffmpegDownload.DownloadProgress;
        FfmpegDownloadStatus = _ffmpegDownload.StatusText;
        IsFFmpegDownloadEnabled = !FfmpegAvailable && !_ffmpegDownload.IsDownloading;

        // 下载完成后刷新
        if (!_ffmpegDownload.IsDownloading && FfmpegDownloadProgress >= 1.0)
        {
            var s = _settings.LoadSettings();
            FfmpegPath = s.FFmpegPath;
            _ffmpeg.FFmpegPath = FfmpegPath;
            CheckFFmpeg();
        }
    }

    private void CheckFFmpeg()
    {
        FfmpegAvailable = _ffmpeg.IsFFmpegAvailable;
        FfmpegStatus = FfmpegAvailable ? "FFmpeg 已就绪" : "未检测到 FFmpeg，媒体工具功能不可用";
        FfmpegSeverity = FfmpegAvailable ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        IsFFmpegDownloadEnabled = !FfmpegAvailable && !_ffmpegDownload.IsDownloading;
    }

    [RelayCommand]
    private void ApplyTheme()
    {
        _theme.SetTheme(AppTheme);
    }

    [RelayCommand]
    private void ApplyAccentColor()
    {
        _theme.SetAccentColor(AccentColor);
    }

    [RelayCommand]
    private void ClearBackground()
    {
        BackgroundImagePath = null;
        _theme.SetBackgroundImage(null);
    }

    partial void OnBackgroundImagePathChanged(string? value)
    {
        _theme.SetBackgroundImage(value);
    }

    // ── 快捷键 ──────────────────────────────────────────────────────────────

    /// <summary>清除选中快捷键（设为禁用）</summary>
    [RelayCommand]
    private void ClearHotkey()
    {
        if (SelectedHotkey == null) return;
        SelectedHotkey.Key = (int)Windows.System.VirtualKey.None;
        SelectedHotkey.Ctrl = false;
        SelectedHotkey.Alt = false;
        SelectedHotkey.Shift = false;
        OnPropertyChanged(nameof(Hotkeys)); // refresh DataGrid
    }

    /// <summary>重置所有快捷键为默认</summary>
    [RelayCommand]
    private void ResetAllHotkeys()
    {
        Hotkeys = new ObservableCollection<HotkeyBinding>(DefaultHotkeys.GetAll());
    }

    /// <summary>从外部触发 UI 刷新快捷键列表</summary>
    public void NotifyHotkeysChanged()
    {
        OnPropertyChanged(nameof(Hotkeys));
    }

    // ── FFmpeg 下载 ──────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task DownloadFFmpegAsync()
    {
        if (_ffmpegDownload.IsDownloading) return;

        var result = await _ffmpegDownload.DownloadAndConfigureAsync();
        if (result != null)
        {
            FfmpegPath = result;
            _ffmpeg.FFmpegPath = result;
            CheckFFmpeg();
        }
    }

    // ── 保存 ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private void SaveSettings()
    {
        var s = _settings.LoadSettings();
        s.AppTheme = AppTheme;
        s.AccentColor = AccentColor;
        s.BackgroundImagePath = BackgroundImagePath;
        s.Volume = Volume;
        s.HardwareDecoding = HardwareDecoding;
        s.AutoPlayNext = AutoPlayNext;
        s.RememberPosition = RememberPosition;
        s.FFmpegPath = FfmpegPath;
        s.Hotkeys = Hotkeys.ToList();
        _ffmpeg.FFmpegPath = FfmpegPath;
        _settings.SaveSettings(s);
        CheckFFmpeg();
    }
}

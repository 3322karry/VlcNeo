using LibVLCSharp.Shared;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using VlcNeo.Models;
using VlcNeo.Services;
using VlcNeo.ViewModels;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace VlcNeo.Views;

public sealed partial class MainPage : Page
{
    public PlayerViewModel ViewModel { get; }
    private readonly IPlayerService _playerSvc;
    private readonly IPlaylistService _playlistSvc;
    private readonly ISettingsService _settingsSvc;

    // 快捷键映射：元组(Key, Ctrl, Alt, Shift) → Action
    private Dictionary<(int Key, bool Ctrl, bool Alt, bool Shift), string> _hotkeyMap = new();

    public MainPage()
    {
        ViewModel = App.Services.GetService(typeof(PlayerViewModel)) as PlayerViewModel
            ?? throw new InvalidOperationException();
        _playerSvc = App.Services.GetService(typeof(IPlayerService)) as IPlayerService
            ?? throw new InvalidOperationException();
        _playlistSvc = App.Services.GetService(typeof(IPlaylistService)) as IPlaylistService
            ?? throw new InvalidOperationException();
        _settingsSvc = App.Services.GetService(typeof(ISettingsService)) as ISettingsService
            ?? throw new InvalidOperationException();

        InitializeComponent();

        ViewModel.Initialize(DispatcherQueue);

        // Register converters in resources
        RegisterConverters();

        BuildHotkeyMap();

        Loaded += MainPage_Loaded;
        Unloaded += MainPage_Unloaded;
    }

    private void BuildHotkeyMap()
    {
        _hotkeyMap.Clear();
        var hotkeys = _settingsSvc.LoadSettings().GetEffectiveHotkeys();
        foreach (var hk in hotkeys)
        {
            // None = disabled
            if (hk.Key == 0 || hk.Key == (int)VirtualKey.None)
                continue;

            // 不允许重复绑定 — 后来的覆盖先前的
            _hotkeyMap[(hk.Key, hk.Ctrl, hk.Alt, hk.Shift)] = hk.Action;
        }
    }

    /// <summary>
    /// 从设置重新加载快捷键映射（当设置页保存后在导航回来时调用）
    /// </summary>
    public void ReloadHotkeys()
    {
        BuildHotkeyMap();
    }

    private void RegisterConverters()
    {
        Resources["BoolToVisInvertedConverter"] = new Helpers.BoolToVisibilityInvertedConverter();
        Resources["MuteIconConverter"] = new Helpers.MuteIconConverter();
        Resources["PlayPauseIconConverter"] = new Helpers.PlayPauseIconConverter();
        Resources["ActiveColorConverter"] = new Helpers.ActiveColorConverter();
        Resources["IntToStringConverter"] = new Helpers.IntToStringConverter();
    }

    private void MainPage_Loaded(object sender, RoutedEventArgs e)
    {
        // Keyboard shortcuts
        KeyDown += MainPage_KeyDown;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        // 从设置页返回时刷新快捷键
        ReloadHotkeys();
    }

    private void MainPage_Unloaded(object sender, RoutedEventArgs e)
    {
        ViewModel.Dispose();
    }

    private void MainPage_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        // 忽略单按修饰键
        if (e.Key is VirtualKey.Control or VirtualKey.Shift or VirtualKey.Menu or
            VirtualKey.LeftWindows or VirtualKey.RightWindows)
            return;

        var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        var alt = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Menu)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        var shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

        var key = (int)e.Key;

        if (_hotkeyMap.TryGetValue((key, ctrl, alt, shift), out var action))
        {
            ExecuteAction(action);
            e.Handled = true;
        }
    }

    private void ExecuteAction(string action)
    {
        switch (action)
        {
            case "PlayPause":        ViewModel.PlayPauseCommand.Execute(null); break;
            case "Stop":             ViewModel.StopCommand.Execute(null); break;
            case "SeekForward":      ViewModel.SeekForwardCommand.Execute(null); break;
            case "SeekBackward":     ViewModel.SeekBackwardCommand.Execute(null); break;
            case "Previous":         ViewModel.PreviousCommand.Execute(null); break;
            case "Next":             ViewModel.NextCommand.Execute(null); break;
            case "VolumeUp":         ViewModel.Volume = Math.Min(200, ViewModel.Volume + 5); break;
            case "VolumeDown":       ViewModel.Volume = Math.Max(0, ViewModel.Volume - 5); break;
            case "ToggleMute":       ViewModel.ToggleMuteCommand.Execute(null); break;
            case "ToggleFullScreen": ViewModel.ToggleFullScreenCommand.Execute(null); break;
            case "NextFrame":        ViewModel.NextFrameCommand.Execute(null); break;
            case "ToggleRepeatOne":  ViewModel.ToggleRepeatOneCommand.Execute(null); break;
            case "ToggleRepeatAll":  ViewModel.ToggleRepeatAllCommand.Execute(null); break;
            case "ToggleShuffle":    ViewModel.ToggleShuffleCommand.Execute(null); break;
        }
    }

    // ── Open file ─────────────────────────────────────────────────────────
    private async void OpenFile_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker
        {
            ViewMode = PickerViewMode.Thumbnail,
            SuggestedStartLocation = PickerLocationId.VideosLibrary
        };
        // Common video/audio extensions
        foreach (var ext in new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv",
                                    ".webm", ".m4v", ".mpg", ".mpeg", ".ts", ".m2ts",
                                    ".mp3", ".aac", ".flac", ".ogg", ".wav", ".m4a",
                                    ".opus", ".wma", ".aiff", ".ape" })
            picker.FileTypeFilter.Add(ext);

        InitializeWithWindow.Initialize(picker,
            WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));

        var file = await picker.PickSingleFileAsync();
        if (file != null)
        {
            _playlistSvc.Add(file.Path);
            _playlistSvc.CurrentIndex = _playlistSvc.Items.Count - 1;
            ViewModel.OpenFile(file.Path);
        }
    }

    // ── Drag & Drop ───────────────────────────────────────────────────────
    private void Page_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;
        e.DragUIOverride.Caption = "打开";
    }

    private async void Page_Drop(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems))
        {
            var items = await e.DataView.GetStorageItemsAsync();
            var mediaExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm", ".m4v",
                ".mpg", ".mpeg", ".ts", ".mp3", ".aac", ".flac", ".ogg", ".wav",
                ".m4a", ".opus", ".wma"
            };

            var files = items
                .OfType<Windows.Storage.StorageFile>()
                .Where(f => mediaExtensions.Contains(Path.GetExtension(f.Path)))
                .Select(f => f.Path)
                .ToList();

            if (files.Count > 0)
            {
                _playlistSvc.AddRange(files);
                _playlistSvc.CurrentIndex = _playlistSvc.Items.Count - files.Count;
                ViewModel.OpenFile(files[0]);
            }
        }
    }

    // ── Progress slider ───────────────────────────────────────────────────
    private void ProgressSlider_PointerPressed(object sender, PointerRoutedEventArgs e)
        => ViewModel.OnSeekStarted();

    private void ProgressSlider_PointerReleased(object sender, PointerRoutedEventArgs e)
        => ViewModel.OnSeekCompleted(ProgressSlider.Value);

    // ── Rate combo ────────────────────────────────────────────────────────
    private void RateCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RateCombo.SelectedItem is ComboBoxItem item &&
            float.TryParse(item.Tag?.ToString(), out var rate))
        {
            ViewModel.PlaybackRate = rate;
        }
    }

    // ── Audio tracks ─────────────────────────────────────────────────────
    private async void AudioTrack_Click(object sender, RoutedEventArgs e)
    {
        var tracks = _playerSvc.GetAudioTracks();
        if (tracks.Length == 0) return;

        var menu = new MenuFlyout();
        foreach (var t in tracks)
        {
            var item = new MenuFlyoutItem { Text = t.Description ?? $"轨道 {t.Id}" };
            item.Click += (_, _) => _playerSvc.SetAudioTrack(t.Id);
            menu.Items.Add(item);
        }
        menu.ShowAt(sender as FrameworkElement);
    }

    // ── Subtitle tracks ───────────────────────────────────────────────────
    private async void SubtitleTrack_Click(object sender, RoutedEventArgs e)
    {
        var tracks = _playerSvc.GetSubtitleTracks();
        var menu = new MenuFlyout();
        var off = new MenuFlyoutItem { Text = "关闭字幕" };
        off.Click += (_, _) => _playerSvc.SetSubtitleTrack(-1);
        menu.Items.Add(off);
        foreach (var t in tracks)
        {
            var item = new MenuFlyoutItem { Text = t.Description ?? $"字幕 {t.Id}" };
            item.Click += (_, _) => _playerSvc.SetSubtitleTrack(t.Id);
            menu.Items.Add(item);
        }
        menu.ShowAt(sender as FrameworkElement);
    }

    // ── Load subtitle file ────────────────────────────────────────────────
    private async void LoadSubtitle_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        foreach (var ext in new[] { ".srt", ".ass", ".ssa", ".vtt", ".sub", ".idx" })
            picker.FileTypeFilter.Add(ext);

        InitializeWithWindow.Initialize(picker,
            WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));

        var file = await picker.PickSingleFileAsync();
        if (file != null)
            _playerSvc.AddSubtitleFile(file.Path);
    }
}

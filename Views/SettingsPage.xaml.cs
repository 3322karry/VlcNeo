using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using VlcNeo.ViewModels;
using Windows.Storage.Pickers;
using Windows.System;
using Windows.UI;
using WinRT.Interop;

namespace VlcNeo.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; }

    // Helper properties for radio button binding (OneTime, doesn't need INPC)
    public bool IsSystemTheme => ViewModel.AppTheme == ElementTheme.Default;
    public bool IsLightTheme => ViewModel.AppTheme == ElementTheme.Light;
    public bool IsDarkTheme => ViewModel.AppTheme == ElementTheme.Dark;

    public SettingsPage()
    {
        ViewModel = App.Services.GetService(typeof(SettingsViewModel)) as SettingsViewModel
            ?? throw new InvalidOperationException();

        InitializeComponent();
        Loaded += SettingsPage_Loaded;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void SettingsPage_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateAccentPreview(ViewModel.AccentColor);
        UpdateBgPreview(ViewModel.BackgroundImagePath);

        // 快捷键列表：监听按键捕获
        HotkeyListView.KeyDown += HotkeyListView_KeyDown;
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.AccentColor))
            UpdateAccentPreview(ViewModel.AccentColor);
        if (e.PropertyName == nameof(ViewModel.BackgroundImagePath))
            UpdateBgPreview(ViewModel.BackgroundImagePath);
        if (e.PropertyName == nameof(ViewModel.IsDownloadingFFmpeg))
            _ = DispatcherQueue.TryEnqueue(() =>
                FFmpegDownloadPanel.Visibility = ViewModel.IsDownloadingFFmpeg ? Visibility.Visible : Visibility.Collapsed);
    }

    // ── 快捷键捕获 ──────────────────────────────────────────────────────────

    private void HotkeyListView_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        var binding = ViewModel.SelectedHotkey;
        if (binding == null) return;

        // 忽略单按修饰键
        if (e.Key is VirtualKey.Control or VirtualKey.Shift or VirtualKey.Menu or
            VirtualKey.LeftWindows or VirtualKey.RightWindows)
        {
            e.Handled = false;
            return;
        }

        // 读取修饰键状态
        var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        var alt = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Menu)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        var shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

        binding.Key = (int)e.Key;
        binding.Ctrl = ctrl;
        binding.Alt = alt;
        binding.Shift = shift;

        // 刷新列表显示
        ViewModel.NotifyHotkeysChanged();
        e.Handled = true;
    }

    private void UpdateAccentPreview(string hexColor)
    {
        try
        {
            var color = ParseHexColor(hexColor);
            AccentPreview.Background = new SolidColorBrush(color);
        }
        catch { }
    }

    private void UpdateBgPreview(string? path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            BgPreviewImage.Source = new BitmapImage(new Uri(path));
            BgPreviewBorder.Visibility = Visibility.Visible;
        }
        else
        {
            BgPreviewImage.Source = null;
            BgPreviewBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is string tag && int.TryParse(tag, out var idx))
        {
            ViewModel.AppTheme = (ElementTheme)idx;
            ViewModel.ApplyThemeCommand.Execute(null);
        }
    }

    private void AccentColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string color)
        {
            ViewModel.AccentColor = color;
            UpdateAccentPreview(color);
        }
    }

    private void ApplyAccentColor_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ApplyAccentColorCommand.Execute(null);

        // Update app-level accent brush dynamically
        try
        {
            var color = ParseHexColor(ViewModel.AccentColor);
            if (Application.Current.Resources.ContainsKey("AppAccentColor"))
                Application.Current.Resources["AppAccentColor"] = color;
            if (Application.Current.Resources.ContainsKey("AppAccentBrush"))
                Application.Current.Resources["AppAccentBrush"] = new SolidColorBrush(color);
        }
        catch { }
    }

    private async void BrowseBackground_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        foreach (var ext in new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif" })
            picker.FileTypeFilter.Add(ext);
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        if (file != null)
        {
            ViewModel.BackgroundImagePath = file.Path;
        }
    }

    private void ClearBackground_Click(object sender, RoutedEventArgs e)
    {
        BgPreviewImage.Source = null;
    }

    private async void FFmpegBrowse_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add(".exe");
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        if (file != null) ViewModel.FfmpegPath = file.Path;
    }

    private void FFmpegCheck_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SaveSettingsCommand.Execute(null);
    }

    private async void FFmpegDownload_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.DownloadFFmpegCommand.ExecuteAsync(null);
    }

    private static Color ParseHexColor(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
            hex = "FF" + hex;
        var a = Convert.ToByte(hex[..2], 16);
        var r = Convert.ToByte(hex[2..4], 16);
        var g = Convert.ToByte(hex[4..6], 16);
        var b = Convert.ToByte(hex[6..8], 16);
        return Color.FromArgb(a, r, g, b);
    }
}

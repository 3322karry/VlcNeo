using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VlcNeo.ViewModels;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace VlcNeo.Views;

public sealed partial class ToolsPage : Page
{
    public ToolsViewModel ViewModel { get; }

    public ToolsPage()
    {
        ViewModel = App.Services.GetService(typeof(ToolsViewModel)) as ToolsViewModel
            ?? throw new InvalidOperationException();
        InitializeComponent();
        Resources["InvertBoolConverter"] = new Helpers.InvertBoolConverter();
    }

    private async void ConvertInput_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickMediaFile();
        if (path != null) ViewModel.ConvertInputFile = path;
    }

    private async void FramesInput_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickMediaFile();
        if (path != null) ViewModel.FramesInputFile = path;
    }

    private async void AudioInput_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickMediaFile();
        if (path != null) ViewModel.AudioInputFile = path;
    }

    private async void MuxVideo_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickMediaFile();
        if (path != null) ViewModel.MuxVideoFile = path;
    }

    private async void MuxAudio_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickAudioFile();
        if (path != null) ViewModel.MuxAudioFile = path;
    }

    private async void CompressInput_Browse(object sender, RoutedEventArgs e)
    {
        var path = await PickVideoFile();
        if (path != null) ViewModel.CompressInputFile = path;
    }

    private void Resolution_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox cb && cb.SelectedItem is string val)
            ViewModel.CompressResolution = val == "原始" ? string.Empty : val;
    }

    private async Task<string?> PickMediaFile()
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.VideosLibrary };
        foreach (var ext in new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm",
                                    ".m4v", ".mpg", ".mpeg", ".ts", ".mp3", ".aac", ".flac",
                                    ".ogg", ".wav", ".m4a" })
            picker.FileTypeFilter.Add(ext);
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private async Task<string?> PickVideoFile()
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.VideosLibrary };
        foreach (var ext in new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".flv" })
            picker.FileTypeFilter.Add(ext);
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private async Task<string?> PickAudioFile()
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.MusicLibrary };
        foreach (var ext in new[] { ".mp3", ".aac", ".flac", ".ogg", ".wav", ".m4a", ".opus" })
            picker.FileTypeFilter.Add(ext);
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }
}

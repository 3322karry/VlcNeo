using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VlcNeo.ViewModels;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace VlcNeo.Views;

public sealed partial class PlaylistPage : Page
{
    public PlaylistViewModel ViewModel { get; }

    public PlaylistPage()
    {
        ViewModel = App.Services.GetService(typeof(PlaylistViewModel)) as PlaylistViewModel
            ?? throw new InvalidOperationException();
        InitializeComponent();
    }

    private async void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker
        {
            ViewMode = PickerViewMode.Thumbnail,
            SuggestedStartLocation = PickerLocationId.VideosLibrary
        };
        foreach (var ext in new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm",
                                    ".m4v", ".mpg", ".mpeg", ".ts", ".mp3", ".aac", ".flac",
                                    ".ogg", ".wav", ".m4a", ".opus", ".wma" })
            picker.FileTypeFilter.Add(ext);

        InitializeWithWindow.Initialize(picker,
            WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));

        var files = await picker.PickMultipleFilesAsync();
        if (files?.Count > 0)
        {
            var playlist = App.Services.GetService(typeof(Services.IPlaylistService)) as Services.IPlaylistService;
            playlist?.AddRange(files.Select(f => f.Path));
        }
    }

    private async void LoadPlaylist_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        picker.FileTypeFilter.Add(".json");
        picker.FileTypeFilter.Add(".m3u");
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSingleFileAsync();
        if (file != null) await ViewModel.LoadPlaylistAsync(file.Path);
    }

    private async void SavePlaylist_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = "playlist"
        };
        picker.FileTypeChoices.Add("JSON 播放列表", new List<string> { ".json" });
        InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!));
        var file = await picker.PickSaveFileAsync();
        if (file != null) await ViewModel.SavePlaylistAsync(file.Path);
    }

    private void ListView_DoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
        => ViewModel.PlaySelectedCommand.Execute(null);

    private void ContextPlay_Click(object sender, RoutedEventArgs e) => ViewModel.PlaySelectedCommand.Execute(null);
    private void ContextMoveUp_Click(object sender, RoutedEventArgs e) => ViewModel.MoveUpCommand.Execute(null);
    private void ContextMoveDown_Click(object sender, RoutedEventArgs e) => ViewModel.MoveDownCommand.Execute(null);
    private void ContextRemove_Click(object sender, RoutedEventArgs e) => ViewModel.RemoveSelectedCommand.Execute(null);

    private void ListView_DragOver(object sender, DragEventArgs e)
        => e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;

    private async void ListView_Drop(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems))
        {
            var items = await e.DataView.GetStorageItemsAsync();
            var paths = items.OfType<Windows.Storage.StorageFile>().Select(f => f.Path);
            var playlist = App.Services.GetService(typeof(Services.IPlaylistService)) as Services.IPlaylistService;
            playlist?.AddRange(paths);
        }
    }
}

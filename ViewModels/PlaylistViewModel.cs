using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using VlcNeo.Models;
using VlcNeo.Services;

namespace VlcNeo.ViewModels;

public partial class PlaylistViewModel : ObservableObject
{
    private readonly IPlaylistService _playlist;
    private readonly IPlayerService _player;

    [ObservableProperty] private ObservableCollection<MediaItem> _items = new();
    [ObservableProperty] private MediaItem? _selectedItem;
    [ObservableProperty] private int _selectedIndex = -1;

    public PlaylistViewModel(IPlaylistService playlist, IPlayerService player)
    {
        _playlist = playlist;
        _player = player;
        _playlist.PlaylistChanged += (_, _) => RefreshItems();
    }

    private void RefreshItems()
    {
        Items = new ObservableCollection<MediaItem>(_playlist.Items);
        SelectedIndex = _playlist.CurrentIndex;
    }

    [RelayCommand]
    private void PlaySelected()
    {
        if (SelectedItem == null) return;
        _playlist.CurrentIndex = _playlist.Items.IndexOf(SelectedItem);
        _player.Open(SelectedItem.FilePath);
        _player.Play();
    }

    [RelayCommand]
    private void RemoveSelected()
    {
        if (SelectedItem == null) return;
        _playlist.Remove(SelectedItem);
    }

    [RelayCommand]
    private void MoveUp()
    {
        if (SelectedIndex <= 0) return;
        _playlist.MoveUp(SelectedIndex);
        SelectedIndex--;
    }

    [RelayCommand]
    private void MoveDown()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Items.Count - 1) return;
        _playlist.MoveDown(SelectedIndex);
        SelectedIndex++;
    }

    [RelayCommand]
    private void ClearAll() => _playlist.Clear();

    public async Task SavePlaylistAsync(string path)
    {
        await _playlist.SaveAsync(path);
    }

    public async Task LoadPlaylistAsync(string path)
    {
        await _playlist.LoadAsync(path);
    }
}

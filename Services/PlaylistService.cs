using Newtonsoft.Json;
using VlcNeo.Models;

namespace VlcNeo.Services;

public interface IPlaylistService
{
    List<MediaItem> Items { get; }
    int CurrentIndex { get; set; }
    bool RepeatOne { get; set; }
    bool RepeatAll { get; set; }
    bool Shuffle { get; set; }

    void Add(string filePath);
    void AddRange(IEnumerable<string> filePaths);
    void Remove(MediaItem item);
    void Clear();
    void MoveUp(int index);
    void MoveDown(int index);

    MediaItem? GetNext();
    MediaItem? GetPrevious();
    MediaItem? GetCurrent();

    Task SaveAsync(string path);
    Task<bool> LoadAsync(string path);

    event EventHandler PlaylistChanged;
}

public class PlaylistService : IPlaylistService
{
    public List<MediaItem> Items { get; } = new();
    public int CurrentIndex { get; set; } = -1;
    public bool RepeatOne { get; set; }
    public bool RepeatAll { get; set; }
    public bool Shuffle { get; set; }

    private readonly Random _rng = new();
    private readonly List<int> _shuffleOrder = new();

    public event EventHandler? PlaylistChanged;

    public void Add(string filePath)
    {
        Items.Add(new MediaItem
        {
            FilePath = filePath,
            Title = Path.GetFileNameWithoutExtension(filePath)
        });
        RebuildShuffle();
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AddRange(IEnumerable<string> filePaths)
    {
        foreach (var f in filePaths)
            Items.Add(new MediaItem { FilePath = f, Title = Path.GetFileNameWithoutExtension(f) });
        RebuildShuffle();
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(MediaItem item)
    {
        var idx = Items.IndexOf(item);
        Items.Remove(item);
        if (CurrentIndex >= idx && CurrentIndex > 0) CurrentIndex--;
        RebuildShuffle();
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        Items.Clear();
        CurrentIndex = -1;
        _shuffleOrder.Clear();
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public void MoveUp(int index)
    {
        if (index <= 0) return;
        (Items[index], Items[index - 1]) = (Items[index - 1], Items[index]);
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public void MoveDown(int index)
    {
        if (index >= Items.Count - 1) return;
        (Items[index], Items[index + 1]) = (Items[index + 1], Items[index]);
        PlaylistChanged?.Invoke(this, EventArgs.Empty);
    }

    public MediaItem? GetCurrent() => CurrentIndex >= 0 && CurrentIndex < Items.Count ? Items[CurrentIndex] : null;

    public MediaItem? GetNext()
    {
        if (Items.Count == 0) return null;
        if (RepeatOne) return GetCurrent();
        if (Shuffle)
        {
            var pos = _shuffleOrder.IndexOf(CurrentIndex);
            var nextPos = (pos + 1) % _shuffleOrder.Count;
            CurrentIndex = _shuffleOrder[nextPos];
            return Items[CurrentIndex];
        }
        var next = CurrentIndex + 1;
        if (next >= Items.Count)
        {
            if (RepeatAll) { CurrentIndex = 0; return Items[0]; }
            return null;
        }
        CurrentIndex = next;
        return Items[CurrentIndex];
    }

    public MediaItem? GetPrevious()
    {
        if (Items.Count == 0) return null;
        var prev = CurrentIndex - 1;
        if (prev < 0)
        {
            if (RepeatAll) { CurrentIndex = Items.Count - 1; return Items[CurrentIndex]; }
            return null;
        }
        CurrentIndex = prev;
        return Items[CurrentIndex];
    }

    private void RebuildShuffle()
    {
        _shuffleOrder.Clear();
        _shuffleOrder.AddRange(Enumerable.Range(0, Items.Count).OrderBy(_ => _rng.Next()));
    }

    public async Task SaveAsync(string path)
    {
        var data = Items.Select(i => i.FilePath).ToList();
        await File.WriteAllTextAsync(path, JsonConvert.SerializeObject(data, Formatting.Indented));
    }

    public async Task<bool> LoadAsync(string path)
    {
        try
        {
            var json = await File.ReadAllTextAsync(path);
            var paths = JsonConvert.DeserializeObject<List<string>>(json);
            if (paths == null) return false;
            Clear();
            AddRange(paths.Where(File.Exists));
            return true;
        }
        catch { return false; }
    }
}

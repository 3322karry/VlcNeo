using LibVLCSharp.Shared;
using System.Linq;
using VlcNeo.Models;

namespace VlcNeo.Services;

public interface IPlayerService : IDisposable
{
    LibVLC LibVLC { get; }
    MediaPlayer MediaPlayer { get; }

    /// <summary>
    /// 在后台线程触发 LibVLC 初始化，避免首次播放时阻塞 UI。
    /// </summary>
    void EnsureInitialized();

    void Open(string filePath);
    void Play();
    void Pause();
    void Stop();
    void TogglePlayPause();
    void Seek(long timeMs);
    void SetVolume(int volume);
    void SetRate(float rate);
    void SetAudioDelay(long delayMs);
    void SetSubtitleDelay(long delayMs);
    void ToggleMute();
    void ToggleFullScreen();
    void NextFrame();
    void PreviousChapter();
    void NextChapter();

    // Track management
    MediaTrack[] GetAudioTracks();
    MediaTrack[] GetSubtitleTracks();
    MediaTrack[] GetVideoTracks();
    void SetAudioTrack(int id);
    void SetSubtitleTrack(int id);
    void SetVideoTrack(int id);
    void AddSubtitleFile(string path);

    // Media info
    MediaItem? CurrentMedia { get; }
    bool IsPlaying { get; }
    long Time { get; }
    long Length { get; }
    float Position { get; set; }
    int Volume { get; set; }
    bool IsMuted { get; }
    float Rate { get; }
}

public class PlayerService : IPlayerService
{
    private bool _disposed;
    private readonly Lazy<LibVLC> _libVLC;
    private readonly Lazy<MediaPlayer> _mediaPlayer;
    private MediaItem? _currentMedia;

    public LibVLC LibVLC => _libVLC.Value;
    public MediaPlayer MediaPlayer => _mediaPlayer.Value;
    public MediaItem? CurrentMedia { get; private set; }

    public PlayerService()
    {
        _libVLC = new Lazy<LibVLC>(CreateLibVLC, LazyThreadSafetyMode.ExecutionAndPublication);
        _mediaPlayer = new Lazy<MediaPlayer>(() => new MediaPlayer(LibVLC), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    private static LibVLC CreateLibVLC()
    {
        Core.Initialize();
        return new LibVLC(enableDebugLogs: false,
            "--no-video-title-show",
            "--avcodec-hw=any");
    }

    /// <summary>
    /// 触发 LibVLC + MediaPlayer 初始化（可在后台线程调用，避免阻塞 UI）。
    /// </summary>
    public void EnsureInitialized()
    {
        if (!_libVLC.IsValueCreated)
        {
            _ = LibVLC; // 触发 LibVLC 初始化
        }
        if (!_mediaPlayer.IsValueCreated)
        {
            _ = MediaPlayer; // 触发 MediaPlayer 初始化
        }
    }

    public void Open(string filePath)
    {
        var media = new Media(LibVLC, filePath, FromType.FromPath);
        media.Parse(MediaParseOptions.ParseLocal);
        MediaPlayer.Media = media;
        CurrentMedia = new MediaItem
        {
            FilePath = filePath,
            Title = Path.GetFileNameWithoutExtension(filePath)
        };
    }

    public void Play() => MediaPlayer.Play();
    public void Pause() => MediaPlayer.Pause();
    public void Stop() => MediaPlayer.Stop();

    public void TogglePlayPause()
    {
        if (MediaPlayer.IsPlaying) MediaPlayer.Pause();
        else MediaPlayer.Play();
    }

    public void Seek(long timeMs) => MediaPlayer.Time = timeMs;

    public void SetVolume(int volume)
    {
        MediaPlayer.Volume = Math.Clamp(volume, 0, 200);
    }

    public void SetRate(float rate) => MediaPlayer.SetRate(rate);

    public void SetAudioDelay(long delayMs) => MediaPlayer.SetAudioDelay(delayMs * 1000);

    public void SetSubtitleDelay(long delayMs) => MediaPlayer.SetSpuDelay(delayMs * 1000);

    public void ToggleMute() => MediaPlayer.ToggleMute();

    public void ToggleFullScreen() => MediaPlayer.ToggleFullscreen();

    public void NextFrame() => MediaPlayer.NextFrame();

    public void PreviousChapter() => MediaPlayer.PreviousChapter();

    public void NextChapter() => MediaPlayer.NextChapter();

    public MediaTrack[] GetAudioTracks() =>
        MediaPlayer.Media?.Tracks?.Where(t => t.TrackType == TrackType.Audio).ToArray() ?? Array.Empty<MediaTrack>();

    public MediaTrack[] GetSubtitleTracks() =>
        MediaPlayer.Media?.Tracks?.Where(t => t.TrackType == TrackType.Text).ToArray() ?? Array.Empty<MediaTrack>();

    public MediaTrack[] GetVideoTracks() =>
        MediaPlayer.Media?.Tracks?.Where(t => t.TrackType == TrackType.Video).ToArray() ?? Array.Empty<MediaTrack>();

    public void SetAudioTrack(int id) => MediaPlayer.SetAudioTrack(id);
    public void SetSubtitleTrack(int id) => MediaPlayer.SetSpu(id);
    public void SetVideoTrack(int id) => MediaPlayer.SetVideoTrack(id);

    public void AddSubtitleFile(string path) => MediaPlayer.AddSlave(MediaSlaveType.Subtitle, path, true);

    public bool IsPlaying => MediaPlayer.IsPlaying;
    public long Time => MediaPlayer.Time;
    public long Length => MediaPlayer.Length;
    public float Position { get => MediaPlayer.Position; set => MediaPlayer.Position = value; }
    public int Volume { get => MediaPlayer.Volume; set => MediaPlayer.Volume = value; }
    public bool IsMuted => MediaPlayer.Mute;
    public float Rate => MediaPlayer.Rate;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_mediaPlayer.IsValueCreated)
        {
            MediaPlayer.Stop();
            MediaPlayer.Dispose();
        }

        if (_libVLC.IsValueCreated)
        {
            LibVLC.Dispose();
        }
    }
}

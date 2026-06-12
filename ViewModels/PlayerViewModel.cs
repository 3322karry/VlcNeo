using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using Microsoft.UI.Dispatching;
using VlcNeo.Models;
using VlcNeo.Services;

namespace VlcNeo.ViewModels;

public partial class PlayerViewModel : ObservableObject, IDisposable
{
    private readonly IPlayerService _player;
    private readonly IPlaylistService _playlist;
    private readonly ISettingsService _settings;
    private DispatcherQueue? _dispatcher;
    private System.Threading.Timer? _progressTimer;
    private bool _isSeeking;
    private bool _disposed;

    // ── Observable Properties ──────────────────────────────────────────────
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private bool _isMuted;
    [ObservableProperty] private double _volume = 100;
    [ObservableProperty] private double _position; // 0..1
    [ObservableProperty] private long _currentTime;
    [ObservableProperty] private long _totalTime;
    [ObservableProperty] private string _currentTitle = "vlc-neo";
    [ObservableProperty] private string _statusText = "就绪";
    [ObservableProperty] private float _playbackRate = 1.0f;
    [ObservableProperty] private bool _isFullScreen;
    [ObservableProperty] private string _elapsedText = "0:00";
    [ObservableProperty] private string _totalText = "0:00";
    [ObservableProperty] private bool _isRepeatOne;
    [ObservableProperty] private bool _isRepeatAll;
    [ObservableProperty] private bool _isShuffle;
    [ObservableProperty] private bool _showSubtitles = true;
    [ObservableProperty] private int _audioDelay;
    [ObservableProperty] private int _subtitleDelay;

    public LibVLC LibVLC => _player.LibVLC;
    public MediaPlayer MediaPlayer => _player.MediaPlayer;

    public PlayerViewModel(IPlayerService player, IPlaylistService playlist, ISettingsService settings)
    {
        _player = player;
        _playlist = playlist;
        _settings = settings;

        var s = settings.LoadSettings();
        Volume = s.Volume;
        PlaybackRate = s.PlaybackRate;
        // 不在构造函数里访问 _player.MediaPlayer，避免触发 VLC 初始化
    }

    public void Initialize(DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher;

        // 延迟订阅播放器事件（此时 MediaPlayer 才会被首次访问）
        SubscribeToPlayerEvents();
        StartProgressTimer();
    }

    private void SubscribeToPlayerEvents()
    {
        _player.MediaPlayer.Playing += (_, _) => UpdateOnDispatcher(() => IsPlaying = true);
        _player.MediaPlayer.Paused += (_, _) => UpdateOnDispatcher(() => IsPlaying = false);
        _player.MediaPlayer.Stopped += (_, _) => UpdateOnDispatcher(() =>
        {
            IsPlaying = false;
            Position = 0;
            ElapsedText = "0:00";
        });
        _player.MediaPlayer.EndReached += (_, _) => UpdateOnDispatcher(OnMediaEnded);
        _player.MediaPlayer.LengthChanged += (_, e) => UpdateOnDispatcher(() =>
        {
            TotalTime = e.Length;
            TotalText = FormatTime(e.Length);
        });
        _player.MediaPlayer.VolumeChanged += (_, e) => UpdateOnDispatcher(() =>
        {
            Volume = e.Volume;
        });
    }

    private void OnMediaEnded()
    {
        var next = _playlist.GetNext();
        if (next != null)
        {
            _player.Open(next.FilePath);
            _player.Play();
            CurrentTitle = next.DisplayTitle;
        }
    }

    private void StartProgressTimer()
    {
        _progressTimer = new System.Threading.Timer(_ =>
        {
            if (!_isSeeking && _player.IsPlaying)
            {
                var t = _player.Time;
                var pos = _player.Position;
                UpdateOnDispatcher(() =>
                {
                    CurrentTime = t;
                    Position = pos;
                    ElapsedText = FormatTime(t);
                });
            }
        }, null, 0, 250);
    }

    private void UpdateOnDispatcher(Action action)
    {
        if (_dispatcher != null)
            _dispatcher.TryEnqueue(() => action());
        else
            action();
    }

    // ── Commands ───────────────────────────────────────────────────────────

    [RelayCommand]
    private void PlayPause()
    {
        _player.TogglePlayPause();
    }

    [RelayCommand]
    private void Stop()
    {
        _player.Stop();
    }

    [RelayCommand]
    private void Previous()
    {
        var prev = _playlist.GetPrevious();
        if (prev != null)
        {
            _player.Open(prev.FilePath);
            _player.Play();
            CurrentTitle = prev.DisplayTitle;
        }
    }

    [RelayCommand]
    private void Next()
    {
        var next = _playlist.GetNext();
        if (next != null)
        {
            _player.Open(next.FilePath);
            _player.Play();
            CurrentTitle = next.DisplayTitle;
        }
    }

    [RelayCommand]
    private void SeekForward()
    {
        _player.Seek(_player.Time + 10000);
    }

    [RelayCommand]
    private void SeekBackward()
    {
        _player.Seek(Math.Max(0, _player.Time - 10000));
    }

    [RelayCommand]
    private void ToggleMute()
    {
        _player.ToggleMute();
        IsMuted = _player.IsMuted;
    }

    [RelayCommand]
    private void ToggleFullScreen()
    {
        IsFullScreen = !IsFullScreen;
    }

    [RelayCommand]
    private void ToggleRepeatOne()
    {
        IsRepeatOne = !IsRepeatOne;
        _playlist.RepeatOne = IsRepeatOne;
        if (IsRepeatOne) IsRepeatAll = false;
    }

    [RelayCommand]
    private void ToggleRepeatAll()
    {
        IsRepeatAll = !IsRepeatAll;
        _playlist.RepeatAll = IsRepeatAll;
        if (IsRepeatAll) IsRepeatOne = false;
    }

    [RelayCommand]
    private void ToggleShuffle()
    {
        IsShuffle = !IsShuffle;
        _playlist.Shuffle = IsShuffle;
    }

    [RelayCommand]
    private void NextFrame()
    {
        _player.NextFrame();
    }

    public void OpenFile(string path)
    {
        _player.Open(path);
        _player.Play();
        CurrentTitle = Path.GetFileNameWithoutExtension(path);
        StatusText = $"正在播放：{CurrentTitle}";
    }

    public void OnSeekStarted() => _isSeeking = true;

    public void OnSeekCompleted(double pos)
    {
        _isSeeking = false;
        _player.Position = (float)pos;
    }

    partial void OnVolumeChanged(double value)
    {
        _player.SetVolume((int)value);
    }

    partial void OnPlaybackRateChanged(float value)
    {
        _player.SetRate(value);
    }

    partial void OnAudioDelayChanged(int value)
    {
        _player.SetAudioDelay(value);
    }

    partial void OnSubtitleDelayChanged(int value)
    {
        _player.SetSubtitleDelay(value);
    }

    private static string FormatTime(long ms)
    {
        var t = TimeSpan.FromMilliseconds(ms);
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _progressTimer?.Dispose();
    }
}

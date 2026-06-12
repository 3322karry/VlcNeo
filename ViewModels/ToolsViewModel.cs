using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using VlcNeo.Models;
using VlcNeo.Services;

namespace VlcNeo.ViewModels;

public partial class ToolsViewModel : ObservableObject
{
    private readonly IFFmpegService _ffmpeg;

    // ── Convert ───────────────────────────────────────────────────────────
    [ObservableProperty] private string _convertInputFile = string.Empty;
    [ObservableProperty] private string _convertOutputFile = string.Empty;
    [ObservableProperty] private string _convertFormat = "mp4";
    [ObservableProperty] private double _convertProgress;
    [ObservableProperty] private string _convertStatus = "就绪";
    [ObservableProperty] private bool _convertRunning;

    // ── Frame Extract ─────────────────────────────────────────────────────
    [ObservableProperty] private string _framesInputFile = string.Empty;
    [ObservableProperty] private string _framesOutputFolder = string.Empty;
    [ObservableProperty] private double _framesFps = 1.0;
    [ObservableProperty] private string _framesFormat = "png";
    [ObservableProperty] private double _framesProgress;
    [ObservableProperty] private string _framesStatus = "就绪";
    [ObservableProperty] private bool _framesRunning;
    [ObservableProperty] private string _framesStartTime = string.Empty;
    [ObservableProperty] private string _framesEndTime = string.Empty;
    [ObservableProperty] private int _framesMaxCount;

    // ── Audio ─────────────────────────────────────────────────────────────
    [ObservableProperty] private string _audioInputFile = string.Empty;
    [ObservableProperty] private string _audioOutputFile = string.Empty;
    [ObservableProperty] private string _audioFormat = "mp3";
    [ObservableProperty] private string _muxVideoFile = string.Empty;
    [ObservableProperty] private string _muxAudioFile = string.Empty;
    [ObservableProperty] private string _muxOutputFile = string.Empty;
    [ObservableProperty] private double _audioProgress;
    [ObservableProperty] private string _audioStatus = "就绪";
    [ObservableProperty] private bool _audioRunning;

    // ── Compress ──────────────────────────────────────────────────────────
    [ObservableProperty] private string _compressInputFile = string.Empty;
    [ObservableProperty] private string _compressOutputFile = string.Empty;
    [ObservableProperty] private int _compressCrf = 23;
    [ObservableProperty] private string _compressPreset = "medium";
    [ObservableProperty] private string _compressResolution = string.Empty;
    [ObservableProperty] private int _compressMaxBitrate;
    [ObservableProperty] private double _compressProgress;
    [ObservableProperty] private string _compressStatus = "就绪";
    [ObservableProperty] private bool _compressRunning;

    public ObservableCollection<string> VideoFormats { get; } = new() { "mp4", "mkv", "avi", "mov", "webm" };
    public ObservableCollection<string> AudioFormats { get; } = new() { "mp3", "aac", "flac", "ogg", "wav" };
    public ObservableCollection<string> AllFormats { get; } = new() { "mp4", "mkv", "avi", "mov", "webm", "mp3", "aac", "flac", "ogg", "wav" };
    public ObservableCollection<string> ImageFormats { get; } = new() { "png", "jpg", "bmp" };
    public ObservableCollection<string> Presets { get; } = new() { "ultrafast", "superfast", "veryfast", "faster", "fast", "medium", "slow", "slower", "veryslow" };
    public ObservableCollection<string> Resolutions { get; } = new() { "原始", "3840x2160", "2560x1440", "1920x1080", "1280x720", "854x480", "640x360" };

    private CancellationTokenSource? _cts;

    public ToolsViewModel(IFFmpegService ffmpeg)
    {
        _ffmpeg = ffmpeg;
    }

    // ── Convert Command ───────────────────────────────────────────────────
    [RelayCommand]
    private async Task StartConvertAsync()
    {
        if (string.IsNullOrEmpty(ConvertInputFile)) return;
        if (string.IsNullOrEmpty(ConvertOutputFile))
            ConvertOutputFile = _ffmpeg.GetOutputPath(ConvertInputFile, ConvertFormat, "converted");

        ConvertRunning = true;
        ConvertProgress = 0;
        ConvertStatus = "转换中…";
        _cts = new CancellationTokenSource();

        var progress = new Progress<double>(p =>
        {
            ConvertProgress = p * 100;
            ConvertStatus = $"转换中… {ConvertProgress:F1}%";
        });

        var ok = await _ffmpeg.ConvertAsync(ConvertInputFile, ConvertOutputFile, ConvertFormat, progress, _cts.Token);
        ConvertRunning = false;
        ConvertStatus = ok ? "转换完成!" : "转换失败";
        if (ok) ConvertProgress = 100;
    }

    // ── Extract Frames Command ────────────────────────────────────────────
    [RelayCommand]
    private async Task StartExtractFramesAsync()
    {
        if (string.IsNullOrEmpty(FramesInputFile)) return;
        if (string.IsNullOrEmpty(FramesOutputFolder))
            FramesOutputFolder = Path.Combine(Path.GetDirectoryName(FramesInputFile)!,
                Path.GetFileNameWithoutExtension(FramesInputFile) + "_frames");

        FramesRunning = true;
        FramesProgress = 0;
        FramesStatus = "抽帧中…";
        _cts = new CancellationTokenSource();

        var opts = new FrameExtractOptions
        {
            InputFile = FramesInputFile,
            OutputFolder = FramesOutputFolder,
            Fps = FramesFps,
            Format = FramesFormat,
            MaxFrames = FramesMaxCount > 0 ? FramesMaxCount : null
        };

        if (!string.IsNullOrEmpty(FramesStartTime) && TimeSpan.TryParse(FramesStartTime, out var st))
            opts.StartTime = st;
        if (!string.IsNullOrEmpty(FramesEndTime) && TimeSpan.TryParse(FramesEndTime, out var et))
            opts.EndTime = et;

        var progress = new Progress<double>(p =>
        {
            FramesProgress = p * 100;
            FramesStatus = $"抽帧中… {FramesProgress:F1}%";
        });

        var ok = await _ffmpeg.ExtractFramesAsync(opts, progress, _cts.Token);
        FramesRunning = false;
        FramesStatus = ok ? $"抽帧完成！输出目录：{FramesOutputFolder}" : "抽帧失败";
    }

    // ── Extract Audio Command ─────────────────────────────────────────────
    [RelayCommand]
    private async Task StartExtractAudioAsync()
    {
        if (string.IsNullOrEmpty(AudioInputFile)) return;
        if (string.IsNullOrEmpty(AudioOutputFile))
            AudioOutputFile = _ffmpeg.GetOutputPath(AudioInputFile, AudioFormat, "audio");

        AudioRunning = true;
        AudioProgress = 0;
        AudioStatus = "提取音频中…";
        _cts = new CancellationTokenSource();

        var progress = new Progress<double>(p =>
        {
            AudioProgress = p * 100;
            AudioStatus = $"提取中… {AudioProgress:F1}%";
        });

        var ok = await _ffmpeg.ExtractAudioAsync(AudioInputFile, AudioOutputFile, AudioFormat, progress, _cts.Token);
        AudioRunning = false;
        AudioStatus = ok ? "音频提取完成!" : "提取失败";
    }

    // ── Mux Audio Command ─────────────────────────────────────────────────
    [RelayCommand]
    private async Task StartMuxAsync()
    {
        if (string.IsNullOrEmpty(MuxVideoFile) || string.IsNullOrEmpty(MuxAudioFile)) return;
        if (string.IsNullOrEmpty(MuxOutputFile))
            MuxOutputFile = _ffmpeg.GetOutputPath(MuxVideoFile, Path.GetExtension(MuxVideoFile), "muxed");

        AudioRunning = true;
        AudioProgress = 0;
        AudioStatus = "封装中…";
        _cts = new CancellationTokenSource();

        var progress = new Progress<double>(p => AudioProgress = p * 100);
        var ok = await _ffmpeg.MuxAudioAsync(MuxVideoFile, MuxAudioFile, MuxOutputFile, progress, _cts.Token);
        AudioRunning = false;
        AudioStatus = ok ? "封装完成!" : "封装失败";
    }

    // ── Compress Command ──────────────────────────────────────────────────
    [RelayCommand]
    private async Task StartCompressAsync()
    {
        if (string.IsNullOrEmpty(CompressInputFile)) return;
        if (string.IsNullOrEmpty(CompressOutputFile))
            CompressOutputFile = _ffmpeg.GetOutputPath(CompressInputFile, "mp4", "compressed");

        CompressRunning = true;
        CompressProgress = 0;
        CompressStatus = "压缩中…";
        _cts = new CancellationTokenSource();

        var opts = new VideoCompressOptions
        {
            InputFile = CompressInputFile,
            OutputFile = CompressOutputFile,
            Crf = CompressCrf,
            Preset = CompressPreset,
            MaxBitrate = CompressMaxBitrate > 0 ? CompressMaxBitrate : null,
            Resolution = CompressResolution is "原始" or "" ? null : CompressResolution
        };

        var progress = new Progress<double>(p =>
        {
            CompressProgress = p * 100;
            CompressStatus = $"压缩中… {CompressProgress:F1}%";
        });

        var ok = await _ffmpeg.CompressVideoAsync(opts, progress, _cts.Token);
        CompressRunning = false;
        CompressStatus = ok ? "压缩完成!" : "压缩失败";
    }

    [RelayCommand]
    private void CancelTask() => _cts?.Cancel();
}

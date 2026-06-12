using System.Diagnostics;
using System.Text.RegularExpressions;
using VlcNeo.Models;

namespace VlcNeo.Services;

public interface IFFmpegService
{
    bool IsFFmpegAvailable { get; }
    string FFmpegPath { get; set; }

    Task<bool> ConvertAsync(string input, string output, string format,
        IProgress<double>? progress = null, CancellationToken ct = default);

    Task<bool> ExtractFramesAsync(FrameExtractOptions opts,
        IProgress<double>? progress = null, CancellationToken ct = default);

    Task<bool> ExtractAudioAsync(string input, string output, string format,
        IProgress<double>? progress = null, CancellationToken ct = default);

    Task<bool> MuxAudioAsync(string videoInput, string audioInput, string output,
        IProgress<double>? progress = null, CancellationToken ct = default);

    Task<bool> CompressVideoAsync(VideoCompressOptions opts,
        IProgress<double>? progress = null, CancellationToken ct = default);

    Task<TimeSpan> GetDurationAsync(string inputFile);

    string GetOutputPath(string inputFile, string extension, string? suffix = null);
}

public class FFmpegService : IFFmpegService
{
    private string _ffmpegPath = "ffmpeg";

    public bool IsFFmpegAvailable => CheckFFmpeg();
    public string FFmpegPath
    {
        get => _ffmpegPath;
        set => _ffmpegPath = value;
    }

    private bool CheckFFmpeg()
    {
        try
        {
            var p = Process.Start(new ProcessStartInfo(_ffmpegPath, "-version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            p?.WaitForExit(3000);
            return p?.ExitCode == 0;
        }
        catch { return false; }
    }

    public async Task<TimeSpan> GetDurationAsync(string inputFile)
    {
        try
        {
            var info = new ProcessStartInfo(_ffmpegPath,
                $"-i \"{inputFile}\" -f null -")
            {
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var p = Process.Start(info)!;
            var err = await p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync();
            var m = Regex.Match(err, @"Duration:\s*(\d+):(\d+):(\d+\.?\d*)");
            if (m.Success)
            {
                var h = int.Parse(m.Groups[1].Value);
                var min = int.Parse(m.Groups[2].Value);
                var sec = double.Parse(m.Groups[3].Value);
                return TimeSpan.FromSeconds(h * 3600 + min * 60 + sec);
            }
        }
        catch { }
        return TimeSpan.Zero;
    }

    public async Task<bool> ConvertAsync(string input, string output, string format,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var duration = await GetDurationAsync(input);
        string extra = format.ToLower() switch
        {
            "mp4" => "-c:v libx264 -c:a aac -movflags +faststart",
            "mkv" => "-c:v copy -c:a copy",
            "avi" => "-c:v libxvid -c:a mp3",
            "mov" => "-c:v libx264 -c:a aac",
            "webm" => "-c:v libvpx-vp9 -c:a libopus",
            "mp3" => "-vn -c:a libmp3lame -q:a 2",
            "aac" => "-vn -c:a aac -b:a 192k",
            "flac" => "-vn -c:a flac",
            "ogg" => "-vn -c:a libvorbis -q:a 4",
            "wav" => "-vn -c:a pcm_s16le",
            _ => ""
        };
        return await RunFFmpegAsync($"-i \"{input}\" {extra} -y \"{output}\"",
            duration, progress, ct);
    }

    public async Task<bool> ExtractFramesAsync(FrameExtractOptions opts,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(opts.OutputFolder);
        var duration = await GetDurationAsync(opts.InputFile);
        var args = new System.Text.StringBuilder();
        args.Append($"-i \"{opts.InputFile}\" ");
        if (opts.StartTime.HasValue) args.Append($"-ss {opts.StartTime.Value.TotalSeconds:F3} ");
        if (opts.EndTime.HasValue) args.Append($"-to {opts.EndTime.Value.TotalSeconds:F3} ");
        args.Append($"-vf fps={opts.Fps} ");
        if (opts.MaxFrames.HasValue) args.Append($"-frames:v {opts.MaxFrames.Value} ");
        var ext = opts.Format.TrimStart('.');
        args.Append($"-y \"{Path.Combine(opts.OutputFolder, "frame_%06d." + ext)}\"");
        return await RunFFmpegAsync(args.ToString(), duration, progress, ct);
    }

    public async Task<bool> ExtractAudioAsync(string input, string output, string format,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var duration = await GetDurationAsync(input);
        var codec = format.ToLower() switch
        {
            "mp3" => "-c:a libmp3lame -q:a 2",
            "aac" => "-c:a aac -b:a 192k",
            "flac" => "-c:a flac",
            "ogg" => "-c:a libvorbis -q:a 4",
            "wav" => "-c:a pcm_s16le",
            _ => "-c:a copy"
        };
        return await RunFFmpegAsync($"-i \"{input}\" -vn {codec} -y \"{output}\"",
            duration, progress, ct);
    }

    public async Task<bool> MuxAudioAsync(string videoInput, string audioInput, string output,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var duration = await GetDurationAsync(videoInput);
        return await RunFFmpegAsync(
            $"-i \"{videoInput}\" -i \"{audioInput}\" -c:v copy -c:a copy -map 0:v:0 -map 1:a:0 -y \"{output}\"",
            duration, progress, ct);
    }

    public async Task<bool> CompressVideoAsync(VideoCompressOptions opts,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var duration = await GetDurationAsync(opts.InputFile);
        var args = new System.Text.StringBuilder();
        args.Append($"-i \"{opts.InputFile}\" ");
        args.Append($"-c:v libx264 -crf {opts.Crf} -preset {opts.Preset} ");
        if (!string.IsNullOrEmpty(opts.Resolution)) args.Append($"-vf scale={opts.Resolution.Replace("x", ":")} ");
        if (opts.MaxBitrate.HasValue) args.Append($"-maxrate {opts.MaxBitrate}k -bufsize {opts.MaxBitrate * 2}k ");
        args.Append("-c:a aac -b:a 128k ");
        args.Append($"-movflags +faststart -y \"{opts.OutputFile}\"");
        return await RunFFmpegAsync(args.ToString(), duration, progress, ct);
    }

    private async Task<bool> RunFFmpegAsync(string args, TimeSpan totalDuration,
        IProgress<double>? progress, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(_ffmpegPath, args)
        {
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var p = Process.Start(psi);
        if (p == null) return false;

        if (progress != null && totalDuration > TimeSpan.Zero)
        {
            p.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                var m = Regex.Match(e.Data, @"time=(\d+):(\d+):(\d+\.?\d*)");
                if (m.Success)
                {
                    var h = int.Parse(m.Groups[1].Value);
                    var min = int.Parse(m.Groups[2].Value);
                    var sec = double.Parse(m.Groups[3].Value);
                    var elapsed = TimeSpan.FromSeconds(h * 3600 + min * 60 + sec);
                    var pct = Math.Min(elapsed.TotalSeconds / totalDuration.TotalSeconds, 1.0);
                    progress.Report(pct);
                }
            };
            p.BeginErrorReadLine();
        }

        try
        {
            await p.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(); } catch { }
            return false;
        }

        return p.ExitCode == 0;
    }

    public string GetOutputPath(string inputFile, string extension, string? suffix = null)
    {
        var dir = Path.GetDirectoryName(inputFile) ?? ".";
        var name = Path.GetFileNameWithoutExtension(inputFile);
        var suf = suffix != null ? $"_{suffix}" : string.Empty;
        return Path.Combine(dir, $"{name}{suf}.{extension.TrimStart('.')}");
    }
}

namespace VlcNeo.Models;

public enum ConvertFormat
{
    MP4, MKV, AVI, MOV, WebM, MP3, AAC, FLAC, OGG, WAV
}

public class FFmpegTask
{
    public string InputFile { get; set; } = string.Empty;
    public string OutputFile { get; set; } = string.Empty;
    public string TaskType { get; set; } = string.Empty; // Convert, ExtractFrames, ExtractAudio, CompressVideo
    public FFmpegStatus Status { get; set; } = FFmpegStatus.Pending;
    public double Progress { get; set; }
    public string StatusText { get; set; } = "等待中";
    public string? ErrorMessage { get; set; }
}

public enum FFmpegStatus
{
    Pending, Running, Completed, Failed, Cancelled
}

public class FrameExtractOptions
{
    public string InputFile { get; set; } = string.Empty;
    public string OutputFolder { get; set; } = string.Empty;
    public double Fps { get; set; } = 1.0;
    public string Format { get; set; } = "png"; // png, jpg, bmp
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public int? MaxFrames { get; set; }
}

public class VideoCompressOptions
{
    public string InputFile { get; set; } = string.Empty;
    public string OutputFile { get; set; } = string.Empty;
    public int Crf { get; set; } = 23; // 0-51, lower=better quality
    public string Preset { get; set; } = "medium"; // ultrafast..veryslow
    public int? MaxBitrate { get; set; } // kbps
    public string? Resolution { get; set; } // e.g. "1920x1080"
    public string Format { get; set; } = "mp4";
}

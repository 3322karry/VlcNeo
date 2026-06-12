using System.Diagnostics;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace VlcNeo.Services;

public interface IFFmpegDownloadService
{
    /// <summary>是否正在下载中</summary>
    bool IsDownloading { get; }

    /// <summary>下载进度 (0.0 ~ 1.0)</summary>
    double DownloadProgress { get; }

    /// <summary>下载状态文本</summary>
    string StatusText { get; }

    /// <summary>事件：进度更新</summary>
    event Action? ProgressChanged;

    /// <summary>开始下载并自动配置 FFmpeg（返回最终 ffmpeg.exe 路径）</summary>
    Task<string?> DownloadAndConfigureAsync(CancellationToken ct = default);
}

public class FFmpegDownloadService : IFFmpegDownloadService
{
    private readonly ISettingsService _settings;
    private readonly HttpClient _http;
    private static readonly string InstallDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VlcNeo", "ffmpeg");

    private bool _isDownloading;
    private double _downloadProgress;
    private string _statusText = "未开始";

    public bool IsDownloading => _isDownloading;
    public double DownloadProgress => _downloadProgress;
    public string StatusText => _statusText;
    public event Action? ProgressChanged;

    // Gyan.dev 提供的 Windows 版 FFmpeg essential builds（稳定版）
    private const string FFmpegBaseUrl = "https://www.gyan.dev/ffmpeg/builds/";

    public FFmpegDownloadService(ISettingsService settings)
    {
        _settings = settings;
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("VlcNeo/1.0");
    }

    private void UpdateStatus(string status, double? progress = null)
    {
        _statusText = status;
        if (progress.HasValue) _downloadProgress = progress.Value;
        ProgressChanged?.Invoke();
    }

    public async Task<string?> DownloadAndConfigureAsync(CancellationToken ct = default)
    {
        if (_isDownloading) return null;

        try
        {
            _isDownloading = true;
            UpdateStatus("正在获取 FFmpeg 下载链接…", 0);

            var downloadUrl = await GetLatestDownloadUrlAsync(ct);
            if (string.IsNullOrEmpty(downloadUrl))
            {
                UpdateStatus("获取下载链接失败，请检查网络", 0);
                return null;
            }

            var fileName = Path.GetFileName(new Uri(downloadUrl).AbsolutePath);
            var downloadDir = Path.Combine(Path.GetTempPath(), "VlcNeo_ffmpeg");
            Directory.CreateDirectory(downloadDir);
            var archivePath = Path.Combine(downloadDir, fileName);

            // 下载
            UpdateStatus($"正在下载 FFmpeg… (0%)", 0);
            await DownloadFileAsync(downloadUrl, archivePath, ct);

            // 解压
            UpdateStatus("正在解压 FFmpeg…", 0.85);
            var extractDir = Path.Combine(downloadDir, "extracted");
            Directory.CreateDirectory(extractDir);
            await Task.Run(() => ExtractArchive(archivePath, extractDir), ct);

            // 查找 ffmpeg.exe
            var ffmpegExe = FindFFmpegExe(extractDir);
            if (ffmpegExe == null)
            {
                UpdateStatus("解压后未找到 ffmpeg.exe", 1);
                return null;
            }

            // 复制到安装目录
            UpdateStatus("正在安装 FFmpeg…", 0.95);
            var finalDir = Path.Combine(InstallDir, "bin");
            if (Directory.Exists(InstallDir))
            {
                try { Directory.Delete(InstallDir, true); } catch { }
            }
            Directory.CreateDirectory(finalDir);

            var binDir = Path.GetDirectoryName(ffmpegExe)!;
            foreach (var file in Directory.GetFiles(binDir))
            {
                var dest = Path.Combine(finalDir, Path.GetFileName(file));
                File.Copy(file, dest, true);
            }

            var finalFFmpeg = Path.Combine(finalDir, "ffmpeg.exe");
            if (!File.Exists(finalFFmpeg)) finalFFmpeg = Path.Combine(finalDir, "ffmpeg");

            // 验证
            var ok = await Task.Run(() => CheckFFmpegExe(finalFFmpeg), ct);
            if (!ok)
            {
                UpdateStatus("安装后的 FFmpeg 无法运行", 1);
                return null;
            }

            // 保存到设置
            var s = _settings.LoadSettings();
            s.FFmpegPath = finalFFmpeg;
            _settings.SaveSettings(s);

            // 清理临时文件
            try { Directory.Delete(downloadDir, true); } catch { }

            UpdateStatus("FFmpeg 安装完成！", 1);
            return finalFFmpeg;
        }
        catch (OperationCanceledException)
        {
            UpdateStatus("下载已取消", 0);
            return null;
        }
        catch (Exception ex)
        {
            UpdateStatus($"安装失败：{ex.Message}", 0);
            return null;
        }
        finally
        {
            _isDownloading = false;
        }
    }

    private async Task<string?> GetLatestDownloadUrlAsync(CancellationToken ct)
    {
        try
        {
            // 从 gyan.dev 首页抓取最新 essential 版本链接
            var html = await _http.GetStringAsync(FFmpegBaseUrl, ct);
            // 匹配类似: href="ffmpeg-release-essentials.zip" 或 ffmpeg-<ver>-essentials_build.zip
            var match = Regex.Match(html, @"href=""(ffmpeg-\d+[\d.]*(?!.*full)[^""]*essentials[^""]*\.(?:zip|7z))""",
                RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return FFmpegBaseUrl.TrimEnd('/') + "/" + match.Groups[1].Value;
            }
        }
        catch { }

        // 回退到已知的发布链接
        return "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";
    }

    private async Task DownloadFileAsync(string url, string destPath, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var totalBytes = response.Content.Headers.ContentLength ?? -1;

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None,
            8192, true);

        var buffer = new byte[8192];
        long downloaded = 0;
        int read;
        var lastReport = DateTime.MinValue;

        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
            downloaded += read;

            // 最多每 300ms 更新一次进度，下载阶段占 80%
            var now = DateTime.UtcNow;
            if (totalBytes > 0 && (now - lastReport).TotalMilliseconds > 300)
            {
                lastReport = now;
                var pct = 0.80 * downloaded / totalBytes;
                var sizeMB = downloaded / (1024.0 * 1024.0);
                var totalMB = totalBytes / (1024.0 * 1024.0);
                UpdateStatus($"正在下载 FFmpeg… {sizeMB:F1} / {totalMB:F1} MB ({downloaded * 100 / totalBytes}%)", pct);
            }
        }
    }

    private static void ExtractArchive(string archivePath, string destDir)
    {
        // 支持 .zip
        if (archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ZipFile.ExtractToDirectory(archivePath, destDir);
            return;
        }

        // .7z 回退：用 7z CLI（如果系统里有的话）
        var sevenZip = FindInPath("7z.exe") ?? FindInPath("7za.exe");
        if (sevenZip != null)
        {
            var p = Process.Start(new ProcessStartInfo(sevenZip, $"x \"{archivePath}\" -o\"{destDir}\" -y")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            p?.WaitForExit(60000);
            return;
        }

        throw new InvalidOperationException("无法解压 .7z 文件（未找到 7z.exe）。请手动安装 FFmpeg。");
    }

    private static string? FindFFmpegExe(string rootDir)
    {
        // 深度优先搜索 ffmpeg.exe（最多 3 层）
        var results = new List<string>();
        SearchDir(rootDir, 0, results);
        return results.FirstOrDefault();

        static void SearchDir(string dir, int depth, List<string> results)
        {
            if (depth > 3 || results.Count > 0) return;
            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    var candidate = Path.Combine(sub, "ffmpeg.exe");
                    if (File.Exists(candidate)) { results.Add(candidate); return; }
                    SearchDir(sub, depth + 1, results);
                    if (results.Count > 0) return;
                }
            }
            catch { }
        }
    }

    private static bool CheckFFmpegExe(string path)
    {
        try
        {
            var p = Process.Start(new ProcessStartInfo(path, "-version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            p?.WaitForExit(5000);
            return p?.ExitCode == 0;
        }
        catch { return false; }
    }

    private static string? FindInPath(string exeName)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            var full = Path.Combine(dir.Trim(), exeName);
            if (File.Exists(full)) return full;
        }
        return null;
    }
}

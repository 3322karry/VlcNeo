using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using VlcNeo.Services;
using VlcNeo.ViewModels;
using VlcNeo.Views;

namespace VlcNeo;

public partial class App : Application
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VlcNeo", "startup.log");

    public static IServiceProvider Services { get; private set; } = null!;
    public static new App Current => (App)Application.Current;
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        try
        {
            Log("=== App constructor start ===");
            InitializeComponent();
            Log("InitializeComponent done");
            ConfigureServices();
            Log("ConfigureServices done");
        }
        catch (Exception ex)
        {
            Log($"App constructor CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            throw;
        }
    }

    private static void ConfigureServices()
    {
        Log("ConfigureServices start");
        var services = new ServiceCollection();

        // Services
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IPlayerService, PlayerService>();
        services.AddSingleton<IPlaylistService, PlaylistService>();
        services.AddSingleton<IFFmpegService, FFmpegService>();
        services.AddSingleton<IFFmpegDownloadService, FFmpegDownloadService>();
        services.AddSingleton<ISettingsService, SettingsService>();

        // ViewModels
        services.AddTransient<PlayerViewModel>();
        services.AddTransient<PlaylistViewModel>();
        services.AddTransient<ToolsViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ShellViewModel>();

        Services = services.BuildServiceProvider();
        Log("ConfigureServices done");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            Log("OnLaunched start");
            MainWindow = new MainWindow();
            Log("MainWindow created");
            MainWindow.Activate();
            Log("MainWindow activated");

            // 后台预初始化 LibVLC，不阻塞 UI 线程
            Task.Run(() =>
            {
                try
                {
                    Log("Background init: start");
                    var playerService = Services.GetRequiredService<IPlayerService>();
                    playerService.EnsureInitialized();
                    Log("Background init: done");
                }
                catch (Exception ex)
                {
                    Log($"Background init failed: {ex.Message}");
                }
            });

            Log("OnLaunched done");
        }
        catch (Exception ex)
        {
            Log($"OnLaunched CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            throw;
        }
    }

    private static void Log(string message)
    {
        try
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n";
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, line);
        }
        catch
        {
            // 忽略日志错误
        }
    }
}

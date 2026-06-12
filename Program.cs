using Microsoft.UI.Xaml;
using System;
using System.IO;
using WinRT;

namespace VlcNeo;

public static class Program
{
    private static string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VlcNeo", "crash.log");

    [STAThread]
    static void Main(string[] args)
    {
        // 全局异常捕获
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            CrashLog($"UNHANDLED: {ex?.GetType().Name}: {ex?.Message}\n{ex?.StackTrace}");
        };

        try
        {
            Log("Main entry");

            // WinUI 3 正确初始化方式（.NET 8 + Windows App SDK 1.6）
            // 自包含部署：Bootstrap 从同目录 DLL 初始化
            // 不使用 OnNoMatch_ShowUI（会在不可见窗口下阻塞）
            var bootstrapOk = Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap.TryInitialize(
                majorMinorVersion: 0x00010600,
                versionTag: "",
                minVersion: new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(1, 6, 0, 0),
                options: Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap.InitializeOptions.None,
                out int actualHr);
            Log($"Bootstrap: ok={bootstrapOk}, actualHr=0x{actualHr:X8}");

            // 方式2（备用）：如果上面失败，用 ComWrappers
            try { ComWrappersSupport.InitializeComWrappers(); } catch (Exception ex) { Log($"ComWrappers: {ex.Message}"); }

            // 启动 WinUI 消息循环
            Log("Calling Application.Start...");
            Application.Start(_ =>
            {
                Log("Application.Start factory called");
                try
                {
                    new App();
                    Log("App created successfully");
                }
                catch (Exception ex)
                {
                    Log($"App creation FAILED: {ex}");
                    throw;
                }
            });
            Log("Application.Start returned (unexpected!)");
        }
        catch (Exception ex)
        {
            Log($"FATAL CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            CrashLog($"FATAL: {ex}");
        }
    }

    private static void Log(string msg)
    {
        try
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n";
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, line);
        }
        catch { }
    }

    private static void CrashLog(string msg)
    {
        try
        {
            File.WriteAllText(LogPath, msg);
        }
        catch { }
    }
}

using System.Diagnostics;
using Microsoft.Win32;

namespace DualNet.Services;

public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "DualNet";

    public StartupOperationResult Apply(bool enabled)
    {
        try
        {
            if (enabled)
            {
                var executablePath = GetExecutablePath();
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    return StartupOperationResult.Fail("无法获取当前程序路径，未能设置开机自启动");
                }

                using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
                if (key is null)
                {
                    return StartupOperationResult.Fail("无法打开当前用户启动项注册表");
                }

                key.SetValue(StartupValueName, QuoteExecutablePath(executablePath), RegistryValueKind.String);
                return StartupOperationResult.Ok("开机自启动已开启");
            }

            using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true))
            {
                key?.DeleteValue(StartupValueName, throwOnMissingValue: false);
            }

            return StartupOperationResult.Ok("开机自启动已关闭");
        }
        catch (Exception exception)
        {
            return StartupOperationResult.Fail($"开机自启动设置失败：{exception.Message}");
        }
    }

    public StartupOperationResult SyncFromSettings(bool enabled)
    {
        return Apply(enabled);
    }

    private static string? GetExecutablePath()
    {
        return Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName;
    }

    private static string QuoteExecutablePath(string executablePath)
    {
        return $"\"{executablePath}\"";
    }
}

public sealed record StartupOperationResult(bool Success, string Message)
{
    public static StartupOperationResult Ok(string message) => new(true, message);
    public static StartupOperationResult Fail(string message) => new(false, message);
}

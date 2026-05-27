using System.Diagnostics;
using System.IO;
using System.Text;
using DualNet.Models;

namespace DualNet.Services;

public enum ScriptHookStage
{
    BeforeEnable,
    AfterEnable,
    AfterClose
}

public sealed class ScriptHookResult
{
    public bool Success { get; init; }
    public bool Skipped { get; init; }
    public string Message { get; init; } = string.Empty;
    public string Output { get; init; } = string.Empty;
}

public sealed class ScriptHookService
{
    private static readonly TimeSpan HookTimeout = TimeSpan.FromSeconds(30);
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ps1",
        ".cmd",
        ".bat",
        ".exe"
    };

    private readonly AppSettingsStore _settingsStore;
    private readonly DebugLogService _debugLogService;

    public ScriptHookService(AppSettingsStore settingsStore, DebugLogService debugLogService)
    {
        _settingsStore = settingsStore;
        _debugLogService = debugLogService;
    }

    public bool HasHook(ScriptHookStage stage)
    {
        var settings = _settingsStore.Load();
        return settings.ScriptHooksEnabled && !string.IsNullOrWhiteSpace(GetPath(settings, stage));
    }

    public async Task<ScriptHookResult> RunAsync(ScriptHookStage stage, CancellationToken cancellationToken = default)
    {
        var settings = _settingsStore.Load();
        var stageName = GetStageName(stage);
        if (!settings.ScriptHooksEnabled)
        {
            return new ScriptHookResult { Success = true, Skipped = true, Message = "脚本钩子未启用" };
        }

        var scriptPath = (GetPath(settings, stage) ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(scriptPath))
        {
            return new ScriptHookResult { Success = true, Skipped = true, Message = $"{stageName}未配置" };
        }

        if (!ValidateConfiguredScriptPath(stageName, scriptPath, out var validationMessage))
        {
            _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "失败", validationMessage);
            return new ScriptHookResult { Success = false, Message = validationMessage };
        }

        try
        {
            var processStartInfo = CreateStartInfo(scriptPath);
            using var process = new Process { StartInfo = processStartInfo, EnableRaisingEvents = true };
            var output = new StringBuilder();
            process.OutputDataReceived += (_, args) => AppendLine(output, args.Data);
            process.ErrorDataReceived += (_, args) => AppendLine(output, args.Data);

            if (!process.Start())
            {
                var message = "脚本进程启动失败";
                _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "失败", message);
                return new ScriptHookResult { Success = false, Message = message };
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(HookTimeout);
            try
            {
                await process.WaitForExitAsync(timeoutSource.Token);
                process.WaitForExit();
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TryKill(process);
                var message = $"脚本执行超过 {HookTimeout.TotalSeconds:0} 秒，已停止";
                _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "失败", message);
                return new ScriptHookResult { Success = false, Message = message, Output = Truncate(output.ToString()) };
            }

            var capturedOutput = Truncate(output.ToString());
            if (process.ExitCode == 0)
            {
                var message = "脚本执行完成";
                _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "成功", CreateLogDetail(message, capturedOutput));
                return new ScriptHookResult { Success = true, Message = message, Output = capturedOutput };
            }

            var failure = $"脚本退出码：{process.ExitCode}";
            _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "失败", CreateLogDetail(failure, capturedOutput));
            return new ScriptHookResult { Success = false, Message = failure, Output = capturedOutput };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _debugLogService.Add("脚本钩子", stageName, scriptPath, "-", "失败", exception.Message);
            return new ScriptHookResult { Success = false, Message = exception.Message };
        }
    }

    public static bool ValidateConfiguredScriptPath(string label, string path, out string message)
    {
        message = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return true;
        }

        try
        {
            if (!Path.IsPathFullyQualified(path))
            {
                message = $"{label}必须使用完整本地路径";
                return false;
            }

            var extension = Path.GetExtension(path);
            if (!SupportedExtensions.Contains(extension))
            {
                message = $"{label}仅支持 .ps1、.cmd、.bat 或 .exe";
                return false;
            }

            if (!File.Exists(path))
            {
                message = $"{label}文件不存在";
                return false;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            message = $"{label}路径无效";
            return false;
        }

        message = "路径有效";
        return true;
    }

    public static string GetStageName(ScriptHookStage stage) =>
        stage switch
        {
            ScriptHookStage.BeforeEnable => "启用前脚本",
            ScriptHookStage.AfterEnable => "启用后脚本",
            ScriptHookStage.AfterClose => "关闭后脚本",
            _ => "脚本钩子"
        };

    private static string GetPath(AppSettings settings, ScriptHookStage stage) =>
        stage switch
        {
            ScriptHookStage.BeforeEnable => settings.BeforeEnableScriptPath,
            ScriptHookStage.AfterEnable => settings.AfterEnableScriptPath,
            ScriptHookStage.AfterClose => settings.AfterCloseScriptPath,
            _ => string.Empty
        };

    private static ProcessStartInfo CreateStartInfo(string scriptPath)
    {
        var extension = Path.GetExtension(scriptPath);
        var startInfo = new ProcessStartInfo
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? Environment.CurrentDirectory
        };

        if (extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.FileName = "powershell.exe";
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-File");
            startInfo.ArgumentList.Add(scriptPath);
            return startInfo;
        }

        if (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".bat", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.FileName = "cmd.exe";
            startInfo.ArgumentList.Add("/d");
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add(scriptPath);
            return startInfo;
        }

        startInfo.FileName = scriptPath;
        return startInfo;
    }

    private static void AppendLine(StringBuilder output, string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        output.AppendLine(line);
    }

    private static string CreateLogDetail(string message, string output) =>
        string.IsNullOrWhiteSpace(output) ? message : $"{message}；输出：{output}";

    private static string Truncate(string value)
    {
        const int maxLength = 4000;
        if (value.Length <= maxLength)
        {
            return value.Trim();
        }

        return value[..maxLength].Trim() + "...";
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // 进程可能已自行退出，忽略即可。
        }
    }
}

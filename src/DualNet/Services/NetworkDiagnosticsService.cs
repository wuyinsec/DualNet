using System.Diagnostics;
using System.Text;

namespace DualNet.Services;

public sealed class NetworkDiagnosticsService
{
    public string CreateSnapshot(string label = "")
    {
        var builder = new StringBuilder();
        builder.AppendLine($"DualNet 网络诊断快照");
        if (!string.IsNullOrWhiteSpace(label))
        {
            builder.AppendLine($"快照标记：{label.Trim()}");
        }

        builder.AppendLine($"生成时间：{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
        builder.AppendLine("说明：以下内容只读取系统网络状态，不写入网卡、路由或 DNS 配置。");
        builder.AppendLine();

        AppendCommand(builder, "接口跃点数", "netsh", "interface ipv4 show interfaces", TimeSpan.FromSeconds(10));
        AppendCommand(builder, "IPv4 路由表", "route", "print -4", TimeSpan.FromSeconds(10));
        AppendCommand(builder, "IP 配置", "ipconfig", "/all", TimeSpan.FromSeconds(25));

        return builder.ToString();
    }

    private static void AppendCommand(StringBuilder builder, string title, string fileName, string arguments, TimeSpan timeout)
    {
        builder.AppendLine($"===== {title} =====");
        builder.AppendLine($"> {fileName} {arguments}");

        var result = RunReadOnlyCommand(fileName, arguments, timeout);
        builder.AppendLine(result);
        builder.AppendLine();
    }

    private static string RunReadOnlyCommand(string fileName, string arguments, TimeSpan timeout)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return "无法启动命令。";
            }

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit((int)timeout.TotalMilliseconds))
            {
                process.Kill(true);
                return $"命令执行超时，已等待 {timeout.TotalSeconds:0} 秒。";
            }

            var output = outputTask.GetAwaiter().GetResult();
            var error = errorTask.GetAwaiter().GetResult();
            var message = string.IsNullOrWhiteSpace(error) ? output : error;
            return string.IsNullOrWhiteSpace(message) ? "命令无输出。" : message.Trim();
        }
        catch (Exception exception)
        {
            return $"命令执行失败：{exception.Message}";
        }
    }
}

using System.Diagnostics;
using System.ComponentModel;
using System.Security.Principal;

namespace DualNet.Services;

public sealed class AdminRestartResult
{
    public bool Started { get; init; }
    public bool UserCancelled { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class AdminPrivilegeService
{
    public bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public AdminRestartResult TryRestartAsAdministrator()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return new AdminRestartResult
            {
                Message = "未能找到当前程序路径，请手动右键以管理员身份运行。"
            };
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = $"--elevated-restart={Environment.ProcessId}",
                UseShellExecute = true,
                Verb = "runas"
            });
            return new AdminRestartResult
            {
                Started = true,
                Message = "已发起管理员权限请求，请在系统弹窗中确认。"
            };
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            return new AdminRestartResult
            {
                UserCancelled = true,
                Message = "你取消了管理员权限请求，DualNet 尚未启用。"
            };
        }
        catch (Exception exception)
        {
            return new AdminRestartResult
            {
                Message = $"未能发起管理员重启：{exception.Message}"
            };
        }
    }
}

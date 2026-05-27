using System.Diagnostics;
using DualNet.Models;

namespace DualNet.Services;

public sealed class NetworkConfigurationService
{
    private readonly NetworkAdapterService _adapterService;

    public NetworkConfigurationService()
        : this(new NetworkAdapterService())
    {
    }

    public NetworkConfigurationService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public AdapterConfiguration CreateConfigurationFromAdapter(NetworkAdapterInfo adapter)
    {
        return new AdapterConfiguration
        {
            AdapterId = adapter.Id,
            AdapterName = adapter.Name,
            AddressMode = adapter.IsDhcpEnabled ? AdapterAddressMode.Dhcp : AdapterAddressMode.Static,
            IpAddress = adapter.IpAddress,
            SubnetMask = adapter.SubnetMask,
            Gateway = adapter.Gateway,
            PreferredDns = adapter.DnsServers.ElementAtOrDefault(0) ?? string.Empty,
            AlternateDns = adapter.DnsServers.ElementAtOrDefault(1) ?? string.Empty,
            InterfaceMetric = adapter.InterfaceMetric
        };
    }

    public NetworkAdapterInfo? FindAdapter(string adapterId)
    {
        return _adapterService.GetAdapters().FirstOrDefault(adapter => adapter.Id == adapterId);
    }

    public RouteOperationResult ApplyConfiguration(AdapterConfiguration configuration)
    {
        return ApplyConfiguration(configuration, strictValidation: true);
    }

    public RouteOperationResult ApplyDualModeIntranetConfiguration(AdapterConfiguration configuration)
    {
        if (configuration.AddressMode == AdapterAddressMode.Dhcp)
        {
            return ApplyConfiguration(configuration, strictValidation: true);
        }

        if (string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return new RouteOperationResult { Success = false, Message = "未选择网卡" };
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.IpAddress) ||
            !NetworkAddressHelper.IsValidIpv4(configuration.SubnetMask) ||
            !NetworkAddressHelper.IsValidIpv4(configuration.Gateway) ||
            !NetworkAddressHelper.IsValidIpv4(configuration.PreferredDns))
        {
            return new RouteOperationResult { Success = false, Message = "双网模式内网静态配置需要填写有效的 IP、子网掩码、路由网关和首选 DNS" };
        }

        var setAddress = RunNetsh($"interface ip set address name=\"{configuration.AdapterName}\" static {configuration.IpAddress} {configuration.SubnetMask} none");
        if (!setAddress.Success)
        {
            return setAddress;
        }

        var dnsResult = ApplyDnsConfiguration(configuration);
        return dnsResult.Success
            ? new RouteOperationResult { Success = true, Message = "内网网卡配置已应用；默认网关未写入，网关仅用于内网静态路由" }
            : dnsResult;
    }

    public RouteOperationResult RestoreConfiguration(AdapterConfiguration configuration)
    {
        if (IsAdapterMissing(configuration.AdapterName))
        {
            return new RouteOperationResult
            {
                Success = true,
                Message = $"网卡“{configuration.AdapterName}”当前不存在，已跳过该网卡恢复"
            };
        }

        var result = ApplyConfiguration(configuration, strictValidation: false);
        if (!result.Success || configuration.InterfaceMetric is null)
        {
            return result;
        }

        var metricResult = SetInterfaceMetric(configuration.AdapterName, configuration.InterfaceMetric.Value);
        return metricResult.Success
            ? new RouteOperationResult { Success = true, Message = $"{result.Message}；接口跃点数已恢复" }
            : metricResult;
    }

    public RouteOperationResult SetInterfaceMetric(string adapterName, int metric)
    {
        if (string.IsNullOrWhiteSpace(adapterName))
        {
            return new RouteOperationResult { Success = false, Message = "未选择网卡，无法设置接口跃点数" };
        }

        if (metric <= 0)
        {
            return new RouteOperationResult { Success = false, Message = "接口跃点数必须大于 0" };
        }

        return RunNetsh($"interface ipv4 set interface name=\"{adapterName}\" metric={metric}");
    }

    private bool IsAdapterMissing(string adapterName)
    {
        if (string.IsNullOrWhiteSpace(adapterName))
        {
            return true;
        }

        return _adapterService.GetAdapters().All(adapter =>
            !string.Equals(adapter.Name, adapterName, StringComparison.OrdinalIgnoreCase));
    }

    private static RouteOperationResult ApplyConfiguration(AdapterConfiguration configuration, bool strictValidation)
    {
        if (string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return new RouteOperationResult { Success = false, Message = "未选择网卡" };
        }

        if (configuration.AddressMode == AdapterAddressMode.Dhcp)
        {
            var addressResult = RunNetsh($"interface ip set address name=\"{configuration.AdapterName}\" source=dhcp");
            if (!addressResult.Success)
            {
                return addressResult;
            }

            return RunNetsh($"interface ip set dns name=\"{configuration.AdapterName}\" source=dhcp");
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.IpAddress) ||
            !NetworkAddressHelper.IsValidIpv4(configuration.SubnetMask) ||
            (strictValidation && !NetworkAddressHelper.IsValidIpv4(configuration.Gateway)) ||
            (strictValidation && !NetworkAddressHelper.IsValidIpv4(configuration.PreferredDns)))
        {
            return new RouteOperationResult { Success = false, Message = "静态配置需要填写有效的 IP、子网掩码、默认网关和首选 DNS" };
        }

        if (!string.IsNullOrWhiteSpace(configuration.Gateway) && !NetworkAddressHelper.IsValidIpv4(configuration.Gateway))
        {
            return new RouteOperationResult { Success = false, Message = "默认网关格式无效" };
        }

        if (!string.IsNullOrWhiteSpace(configuration.PreferredDns) && !NetworkAddressHelper.IsValidIpv4(configuration.PreferredDns))
        {
            return new RouteOperationResult { Success = false, Message = "首选 DNS 格式无效" };
        }

        if (!string.IsNullOrWhiteSpace(configuration.AlternateDns) && !NetworkAddressHelper.IsValidIpv4(configuration.AlternateDns))
        {
            return new RouteOperationResult { Success = false, Message = "备用 DNS 格式无效" };
        }

        var gateway = string.IsNullOrWhiteSpace(configuration.Gateway) ? "none" : configuration.Gateway;
        var setAddress = RunNetsh($"interface ip set address name=\"{configuration.AdapterName}\" static {configuration.IpAddress} {configuration.SubnetMask} {gateway}");
        if (!setAddress.Success)
        {
            return setAddress;
        }

        if (string.IsNullOrWhiteSpace(configuration.PreferredDns))
        {
            return RunNetsh($"interface ip set dns name=\"{configuration.AdapterName}\" source=dhcp");
        }

        var setDns = RunNetsh($"interface ip set dns name=\"{configuration.AdapterName}\" static {configuration.PreferredDns} primary");
        if (!setDns.Success)
        {
            return setDns;
        }

        if (!string.IsNullOrWhiteSpace(configuration.AlternateDns))
        {
            return RunNetsh($"interface ip add dns name=\"{configuration.AdapterName}\" {configuration.AlternateDns} index=2");
        }

        return new RouteOperationResult { Success = true, Message = "网卡 IP/DNS 配置已应用" };
    }

    private static RouteOperationResult ApplyDnsConfiguration(AdapterConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.PreferredDns))
        {
            return RunNetsh($"interface ip set dns name=\"{configuration.AdapterName}\" source=dhcp");
        }

        var setDns = RunNetsh($"interface ip set dns name=\"{configuration.AdapterName}\" static {configuration.PreferredDns} primary");
        if (!setDns.Success)
        {
            return setDns;
        }

        if (!string.IsNullOrWhiteSpace(configuration.AlternateDns))
        {
            return RunNetsh($"interface ip add dns name=\"{configuration.AdapterName}\" {configuration.AlternateDns} index=2");
        }

        return new RouteOperationResult { Success = true, Message = "DNS 配置已应用" };
    }

    private static RouteOperationResult RunNetsh(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh",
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
                return new RouteOperationResult { Success = false, Message = "无法启动 netsh 命令" };
            }

            if (!process.WaitForExit(15000))
            {
                process.Kill(true);
                return new RouteOperationResult { Success = false, Message = "netsh 命令执行超时" };
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            var message = string.IsNullOrWhiteSpace(error) ? output : error;
            var success = process.ExitCode == 0 || IsSuccessfulNetshMessage(message);
            return new RouteOperationResult
            {
                Success = success,
                Message = string.IsNullOrWhiteSpace(message) ? "netsh 命令已执行" : message.Trim()
            };
        }
        catch (Exception ex)
        {
            return new RouteOperationResult { Success = false, Message = ex.Message };
        }
    }

    private static bool IsSuccessfulNetshMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("已在此接口上启用", StringComparison.OrdinalIgnoreCase)
            || message.Contains("确定", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Ok.", StringComparison.OrdinalIgnoreCase);
    }
}

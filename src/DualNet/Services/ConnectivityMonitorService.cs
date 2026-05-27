using DualNet.Models;

namespace DualNet.Services;

public sealed class ConnectivityMonitorService
{
    private readonly NetworkAdapterService _adapterService;
    private readonly NetworkProbeService _probeService;

    public ConnectivityMonitorService()
        : this(new NetworkAdapterService(), new NetworkProbeService())
    {
    }

    public ConnectivityMonitorService(NetworkAdapterService adapterService, NetworkProbeService probeService)
    {
        _adapterService = adapterService;
        _probeService = probeService;
    }

    public async Task<IReadOnlyList<ConnectivityMonitorResult>> CheckAsync(SiteProfile profile, CancellationToken cancellationToken = default)
    {
        var adapters = _adapterService.GetAdapters();
        var tasks = new List<Task<ConnectivityMonitorResult>>();

        if (profile.NetworkMode == NetworkMode.Single)
        {
            tasks.Add(CheckTargetAsync("单网目标", profile.IntranetCheckTarget, profile.IntranetAdapter, adapters, cancellationToken));
            tasks.Add(CheckGatewayAsync("当前网关", profile.IntranetAdapter, adapters, cancellationToken));
        }
        else
        {
            tasks.Add(CheckTargetAsync("内网目标", profile.IntranetCheckTarget, profile.IntranetAdapter, adapters, cancellationToken));
            tasks.Add(CheckTargetAsync("外网目标", profile.InternetCheckTarget, profile.InternetAdapter, adapters, cancellationToken));
            tasks.Add(CheckGatewayAsync("内网网关", profile.IntranetAdapter, adapters, cancellationToken));
            tasks.Add(CheckGatewayAsync("外网网关", profile.InternetAdapter, adapters, cancellationToken));
        }

        return await Task.WhenAll(tasks);
    }

    private async Task<ConnectivityMonitorResult> CheckTargetAsync(
        string name,
        string target,
        AdapterConfiguration configuration,
        IReadOnlyList<NetworkAdapterInfo> adapters,
        CancellationToken cancellationToken)
    {
        var adapter = ResolveAdapter(configuration, adapters);
        var sourceIp = ResolveSourceIp(configuration, adapter);
        var gateway = ResolveGateway(configuration, adapter);
        var validationFailure = ValidateAdapter(adapter, sourceIp);
        if (!string.IsNullOrWhiteSpace(validationFailure))
        {
            return BuildFailedResult(name, adapter, sourceIp, gateway, target, "未检测", validationFailure);
        }

        var result = await _probeService.ProbeAsync(target, sourceIp, cancellationToken);
        return BuildResult(name, adapter, sourceIp, gateway, target, result);
    }

    private async Task<ConnectivityMonitorResult> CheckGatewayAsync(
        string name,
        AdapterConfiguration configuration,
        IReadOnlyList<NetworkAdapterInfo> adapters,
        CancellationToken cancellationToken)
    {
        var adapter = ResolveAdapter(configuration, adapters);
        var sourceIp = ResolveSourceIp(configuration, adapter);
        var gateway = ResolveGateway(configuration, adapter);
        var validationFailure = ValidateAdapter(adapter, sourceIp);
        if (!string.IsNullOrWhiteSpace(validationFailure))
        {
            return BuildFailedResult(name, adapter, sourceIp, gateway, gateway, "网关", validationFailure);
        }

        if (string.IsNullOrWhiteSpace(gateway))
        {
            return BuildFailedResult(name, adapter, sourceIp, gateway, "-", "网关", "未配置网关");
        }

        var result = await _probeService.ProbeAsync(gateway, sourceIp, cancellationToken);
        return BuildResult(name, adapter, sourceIp, gateway, gateway, result, withTargetKind: "网关 Ping");
    }

    private static NetworkAdapterInfo? ResolveAdapter(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (!string.IsNullOrWhiteSpace(configuration.AdapterId))
        {
            var adapterById = adapters.FirstOrDefault(adapter => adapter.Id == configuration.AdapterId);
            if (adapterById is not null)
            {
                return adapterById;
            }
        }

        if (!string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return adapters.FirstOrDefault(adapter => string.Equals(adapter.Name, configuration.AdapterName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static string ResolveSourceIp(AdapterConfiguration configuration, NetworkAdapterInfo? adapter) =>
        string.IsNullOrWhiteSpace(adapter?.IpAddress) ? configuration.IpAddress : adapter.IpAddress;

    private static string ResolveGateway(AdapterConfiguration configuration, NetworkAdapterInfo? adapter) =>
        string.IsNullOrWhiteSpace(adapter?.Gateway) ? configuration.Gateway : adapter.Gateway;

    private static string ValidateAdapter(NetworkAdapterInfo? adapter, string sourceIp)
    {
        if (adapter is null)
        {
            return "找不到已配置网卡";
        }

        if (!adapter.IsConnected)
        {
            return "网卡未连接";
        }

        return NetworkAddressHelper.IsValidIpv4(sourceIp) ? string.Empty : "网卡没有可用 IPv4";
    }

    private static ConnectivityMonitorResult BuildResult(
        string name,
        NetworkAdapterInfo? adapter,
        string sourceIp,
        string gateway,
        string target,
        NetworkProbeResult probeResult,
        string? withTargetKind = null) =>
        new()
        {
            Name = name,
            AdapterName = adapter?.Name ?? "-",
            AdapterIp = string.IsNullOrWhiteSpace(sourceIp) ? "-" : sourceIp,
            Gateway = string.IsNullOrWhiteSpace(gateway) ? "-" : gateway,
            Target = string.IsNullOrWhiteSpace(target) ? "-" : target,
            TargetKind = withTargetKind ?? probeResult.TargetKind,
            LatencyText = probeResult.LatencyText,
            FailureReason = probeResult.FailureReason,
            Suggestion = BuildSuggestion(probeResult.IsSuccess, withTargetKind ?? probeResult.TargetKind, probeResult.FailureReason),
            StatusText = probeResult.IsSuccess ? "正常" : "异常",
            IsSuccess = probeResult.IsSuccess
        };

    private static ConnectivityMonitorResult BuildFailedResult(
        string name,
        NetworkAdapterInfo? adapter,
        string sourceIp,
        string gateway,
        string target,
        string targetKind,
        string failureReason) =>
        new()
        {
            Name = name,
            AdapterName = adapter?.Name ?? "-",
            AdapterIp = string.IsNullOrWhiteSpace(sourceIp) ? "-" : sourceIp,
            Gateway = string.IsNullOrWhiteSpace(gateway) ? "-" : gateway,
            Target = string.IsNullOrWhiteSpace(target) ? "-" : target,
            TargetKind = targetKind,
            LatencyText = "-",
            FailureReason = failureReason,
            Suggestion = BuildSuggestion(false, targetKind, failureReason),
            StatusText = "异常",
            IsSuccess = false
        };

    private static string BuildSuggestion(bool isSuccess, string targetKind, string failureReason)
    {
        if (isSuccess)
        {
            return targetKind.Contains("网关", StringComparison.OrdinalIgnoreCase)
                ? "网关可达，可作为网卡出口对照"
                : "目标可达，当前出口基本正常";
        }

        if (failureReason.Contains("找不到", StringComparison.OrdinalIgnoreCase))
        {
            return "到方案配置重新选择当前可见网卡";
        }

        if (failureReason.Contains("未配置网关", StringComparison.OrdinalIgnoreCase))
        {
            return "确认该网卡是否需要网关，内网专线可为空";
        }

        if (failureReason.Contains("IPv4", StringComparison.OrdinalIgnoreCase) ||
            failureReason.Contains("未连接", StringComparison.OrdinalIgnoreCase))
        {
            return "检查网线/Wi-Fi、DHCP 或静态 IP 配置";
        }

        if (targetKind.Contains("Ping", StringComparison.OrdinalIgnoreCase))
        {
            return "很多内网禁 Ping，建议改填实际开放的 IP:端口";
        }

        if (targetKind.Contains("HTTP", StringComparison.OrdinalIgnoreCase))
        {
            return "确认浏览器可访问，或换成实际服务地址/端口";
        }

        if (targetKind.Contains("TCP", StringComparison.OrdinalIgnoreCase))
        {
            return "确认目标端口开放、防火墙和路由规则";
        }

        return "打开诊断快照，对比默认路由、DNS 和网卡状态";
    }
}

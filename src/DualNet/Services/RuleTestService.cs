using System.Net;
using System.Net.Sockets;
using DualNet.Models;

namespace DualNet.Services;

public sealed class RuleTestService
{
    private readonly NetworkAdapterService _adapterService;

    public RuleTestService()
        : this(new NetworkAdapterService())
    {
    }

    public RuleTestService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public RuleTestResult Test(SiteProfile profile, string target)
    {
        target = target.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            return Create(target, "-", "-", "失败", "请输入 IP 或域名");
        }

        if (profile.NetworkMode == NetworkMode.Single)
        {
            return Create(target, "单网模式", profile.IntranetAdapter.AdapterName, "命中", "单网模式下全部使用当前网卡配置，不做分流路由。");
        }

        var resolvedIps = ResolveTargetIps(target, out var resolveDetail);
        if (resolvedIps.Count == 0)
        {
            return Create(target, "无法解析", "-", "失败", resolveDetail);
        }

        var adapters = _adapterService.GetAdapters();
        var intranetAdapter = adapters.FirstOrDefault(adapter => adapter.Id == profile.IntranetAdapter.AdapterId);
        var targets = RouteTargetHelper.GetEffectiveTargets(profile, intranetAdapter);
        foreach (var ipAddress in resolvedIps)
        {
            var matchedTarget = targets.FirstOrDefault(route => NetworkAddressHelper.IsIpInCidr(ipAddress, route.Cidr));
            if (matchedTarget is not null)
            {
                var gateway = profile.IntranetAdapter.AddressMode == AdapterAddressMode.Static
                    ? profile.IntranetAdapter.Gateway
                    : intranetAdapter?.Gateway ?? string.Empty;
                return Create(
                    target,
                    $"内网规则 {matchedTarget.Cidr}",
                    profile.IntranetAdapter.AdapterName,
                    "命中",
                    $"解析到 {ipAddress}，命中 {matchedTarget.Cidr}，将走内网网卡；下一跳 {BlankToDash(gateway)}，metric 1。");
            }
        }

        return Create(
            target,
            "外网默认",
            profile.InternetAdapter.AdapterName,
            "未命中",
            $"解析到 {string.Join(", ", resolvedIps.Select(ip => ip.ToString()))}，未命中内网规则，将走系统默认出口，也就是外网网卡。");
    }

    private static RuleTestResult Create(string target, string rule, string adapter, string status, string detail)
    {
        return new RuleTestResult
        {
            Target = target,
            Rule = string.IsNullOrWhiteSpace(rule) ? "-" : rule,
            Adapter = string.IsNullOrWhiteSpace(adapter) ? "-" : adapter,
            Status = status,
            Detail = detail
        };
    }

    private static IReadOnlyList<IPAddress> ResolveTargetIps(string target, out string detail)
    {
        detail = string.Empty;
        try
        {
            var host = ExtractHost(target);
            if (IPAddress.TryParse(host, out var parsedIp))
            {
                if (parsedIp.AddressFamily != AddressFamily.InterNetwork)
                {
                    detail = "暂不支持 IPv6 规则解释";
                    return [];
                }

                return [parsedIp];
            }

            var addresses = Dns.GetHostAddresses(host)
                .Where(address => address.AddressFamily == AddressFamily.InterNetwork)
                .Distinct()
                .ToList();
            if (addresses.Count == 0)
            {
                detail = $"无法把 {host} 解析为 IPv4 地址";
            }

            return addresses;
        }
        catch (Exception exception)
        {
            detail = $"目标解析失败：{exception.Message}";
            return [];
        }
    }

    private static string ExtractHost(string target)
    {
        if (Uri.TryCreate(target, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host))
        {
            return uri.Host;
        }

        if (ConnectionTargetHelper.TryCreateTcpEndpoint(target, out var tcpHost, out _))
        {
            return tcpHost;
        }

        return target.Trim();
    }

    private static string BlankToDash(string value) => string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
}

using System.Net;
using DualNet.Models;

namespace DualNet.Services;

public sealed class DnsStrategyService
{
    private readonly NetworkAdapterService _adapterService;

    public DnsStrategyService()
        : this(new NetworkAdapterService())
    {
    }

    public DnsStrategyService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public IReadOnlyList<DnsStrategyInsight> Analyze(SiteProfile profile)
    {
        var adapters = _adapterService.GetAdapters();
        var insights = new List<DnsStrategyInsight>();

        if (profile.NetworkMode == NetworkMode.Single)
        {
            AddSingleModeInsights(profile, adapters, insights);
        }
        else
        {
            AddDualModeInsights(profile, adapters, insights);
        }

        insights.Add(new DnsStrategyInsight
        {
            LevelText = "说明",
            Title = "当前版本不写入域名分流",
            Description = "DualNet 当前只写网卡配置和 IPv4 路由规则，不修改 hosts、NRPT 或系统 DNS 策略。",
            Suggestion = "如果现场必须按域名分流，先保留为诊断需求，后续再单独评估 NRPT 或企业 DNS 策略。"
        });

        return insights;
    }

    private static void AddSingleModeInsights(SiteProfile profile, IReadOnlyList<NetworkAdapterInfo> adapters, List<DnsStrategyInsight> insights)
    {
        var adapter = ResolveAdapter(profile.IntranetAdapter, adapters);
        var dnsText = FormatDns(profile.IntranetAdapter, adapter);
        insights.Add(new DnsStrategyInsight
        {
            LevelText = "单网",
            Title = "单网模式 DNS 跟随当前网卡",
            Description = $"当前检测目标：{Fallback(profile.IntranetCheckTarget)}；当前 DNS：{dnsText}。",
            Suggestion = "单网模式不做路由分流，若公网域名检测异常，优先检查该网卡是否拿到 DNS、默认网关和可用 IPv4。"
        });
    }

    private static void AddDualModeInsights(SiteProfile profile, IReadOnlyList<NetworkAdapterInfo> adapters, List<DnsStrategyInsight> insights)
    {
        var intranetAdapter = ResolveAdapter(profile.IntranetAdapter, adapters);
        var internetAdapter = ResolveAdapter(profile.InternetAdapter, adapters);
        var intranetDns = FormatDns(profile.IntranetAdapter, intranetAdapter);
        var internetDns = FormatDns(profile.InternetAdapter, internetAdapter);

        insights.Add(new DnsStrategyInsight
        {
            LevelText = "风险",
            Title = "双网慢不一定只由路由造成",
            Description = $"内网 DNS：{intranetDns}；外网 DNS：{internetDns}。",
            Suggestion = "若公网 IP 访问正常但公网域名慢，重点看 DNS 顺序或内网 DNS 超时；公网 IP 也慢则优先看默认路由。"
        });

        if (IsDomainLikeTarget(profile.IntranetCheckTarget))
        {
            insights.Add(new DnsStrategyInsight
            {
                LevelText = "提醒",
                Title = "内网检测目标依赖域名解析",
                Description = $"内网检测目标 `{profile.IntranetCheckTarget}` 看起来不是纯 IP 或端口地址。",
                Suggestion = "如果内网 DNS 只在现场可用，建议内网检测目标优先填真实服务的 IP:端口，减少 DNS 干扰。"
            });
        }

        if (IsDomainLikeTarget(profile.InternetCheckTarget))
        {
            insights.Add(new DnsStrategyInsight
            {
                LevelText = "提醒",
                Title = "外网检测目标依赖公网 DNS",
                Description = $"外网检测目标 `{profile.InternetCheckTarget}` 需要公网 DNS 能正常解析。",
                Suggestion = "如果外网检测偶发慢，可同时准备一个公网 IP:端口 或 URL 作为对照，用于区分 DNS 慢和路由慢。"
            });
        }

        if (!IsDomainLikeTarget(profile.IntranetCheckTarget) && !IsDomainLikeTarget(profile.InternetCheckTarget))
        {
            insights.Add(new DnsStrategyInsight
            {
                LevelText = "正常",
                Title = "检测目标已基本避开 DNS 变量",
                Description = "当前内外网检测目标不明显依赖域名解析。",
                Suggestion = "如果仍出现访问慢，下一步优先看路由表、接口 metric 和目标端口可达性。"
            });
        }
    }

    private static NetworkAdapterInfo? ResolveAdapter(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (!string.IsNullOrWhiteSpace(configuration.AdapterId))
        {
            var byId = adapters.FirstOrDefault(adapter => adapter.Id == configuration.AdapterId);
            if (byId is not null)
            {
                return byId;
            }
        }

        if (!string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return adapters.FirstOrDefault(adapter => string.Equals(adapter.Name, configuration.AdapterName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static string FormatDns(AdapterConfiguration configuration, NetworkAdapterInfo? adapter)
    {
        var currentDns = adapter?.DnsServers.Where(server => !string.IsNullOrWhiteSpace(server)).ToList() ?? [];
        if (currentDns.Count > 0)
        {
            return string.Join(", ", currentDns);
        }

        var configuredDns = new[] { configuration.PreferredDns, configuration.AlternateDns }
            .Where(NetworkAddressHelper.IsValidIpv4)
            .ToList();
        return configuredDns.Count > 0 ? string.Join(", ", configuredDns) : "未检测到 IPv4 DNS";
    }

    private static bool IsDomainLikeTarget(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        var normalizedTarget = target.Trim();
        if (ConnectionTargetHelper.TryCreateTcpEndpoint(normalizedTarget, out var tcpHost, out _))
        {
            return !IPAddress.TryParse(tcpHost, out _);
        }

        if (ConnectionTargetHelper.IsHttpTarget(normalizedTarget) &&
            Uri.TryCreate(normalizedTarget, UriKind.Absolute, out var uri))
        {
            return !IPAddress.TryParse(uri.Host, out _);
        }

        return !IPAddress.TryParse(normalizedTarget, out _);
    }

    private static string Fallback(string value) => string.IsNullOrWhiteSpace(value) ? "未配置" : value;
}

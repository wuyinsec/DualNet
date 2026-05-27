using DualNet.Models;

namespace DualNet.Services;

public sealed class NetworkPreflightService
{
    private readonly NetworkAdapterService _adapterService;
    private readonly RouteService _routeService;

    public NetworkPreflightService()
        : this(new NetworkAdapterService(), new RouteService())
    {
    }

    public NetworkPreflightService(NetworkAdapterService adapterService, RouteService routeService)
    {
        _adapterService = adapterService;
        _routeService = routeService;
    }

    public NetworkPreflightReport CreateReport(SiteProfile profile)
    {
        var adapters = _adapterService.GetAdapters();
        var intranetAdapter = adapters.FirstOrDefault(adapter => adapter.Id == profile.IntranetAdapter.AdapterId);
        var internetAdapter = adapters.FirstOrDefault(adapter => adapter.Id == profile.InternetAdapter.AdapterId);
        var items = new List<NetworkPreflightItem>();

        items.Add(new NetworkPreflightItem
        {
            Section = "方案",
            Title = profile.NetworkMode == NetworkMode.Single ? "单网模式" : "双网模式",
            Detail = profile.NetworkMode == NetworkMode.Single
                ? "只写入当前网卡 IP/DNS，不写入分流路由。"
                : "外网作为唯一默认出口，内网只通过显式静态路由命中。",
            Severity = NetworkPreflightSeverity.Info
        });

        AddAdapterItem(items, profile.NetworkMode == NetworkMode.Single ? "网卡配置" : "内网网卡", profile.IntranetAdapter, intranetAdapter);
        if (profile.NetworkMode == NetworkMode.Dual)
        {
            AddAdapterItem(items, "外网网卡", profile.InternetAdapter, internetAdapter);
            AddRouteItems(items, profile, intranetAdapter);
            AddMetricItems(items, profile, intranetAdapter, internetAdapter);
        }
        else
        {
            items.Add(new NetworkPreflightItem
            {
                Section = "路由",
                Title = "单网模式不写路由",
                Detail = "关闭 DualNet 时默认保留网卡配置，除非在系统配置中开启单网关闭恢复。",
                Severity = NetworkPreflightSeverity.Success
            });
        }

        AddCheckTargetItems(items, profile);

        var errors = items.Count(item => item.Severity == NetworkPreflightSeverity.Error);
        var warnings = items.Count(item => item.Severity == NetworkPreflightSeverity.Warning);
        return new NetworkPreflightReport
        {
            Title = "启用前预检",
            Summary = errors > 0
                ? $"发现 {errors} 个风险，建议修正后再启用。"
                : warnings > 0
                    ? $"发现 {warnings} 个注意项，确认符合现场预期后可继续。"
                    : "预检通过，当前方案符合 DualNet 分流策略。",
            Items = items
        };
    }

    private static void AddAdapterItem(
        ICollection<NetworkPreflightItem> items,
        string title,
        AdapterConfiguration configuration,
        NetworkAdapterInfo? currentAdapter)
    {
        if (currentAdapter is null)
        {
            items.Add(new NetworkPreflightItem
            {
                Section = "网卡",
                Title = $"{title} 不存在",
                Detail = string.IsNullOrWhiteSpace(configuration.AdapterName)
                    ? "尚未选择网卡。"
                    : $"{configuration.AdapterName} 当前不存在，请重新选择。",
                Severity = NetworkPreflightSeverity.Error
            });
            return;
        }

        var mode = configuration.AddressMode == AdapterAddressMode.Dhcp
            ? $"DHCP，当前 IP {BlankToDash(currentAdapter.IpAddress)}"
            : $"静态 IP {BlankToDash(configuration.IpAddress)} / 网关 {BlankToDash(configuration.Gateway)} / DNS {BlankToDash(configuration.PreferredDns)}";
        items.Add(new NetworkPreflightItem
        {
            Section = "网卡",
            Title = $"{title}：{currentAdapter.Name}",
            Detail = $"{mode}；接口索引 {currentAdapter.InterfaceIndex}，当前 metric {currentAdapter.InterfaceMetric?.ToString() ?? "-"}。",
            Severity = currentAdapter.IsConnected ? NetworkPreflightSeverity.Success : NetworkPreflightSeverity.Error
        });
    }

    private void AddRouteItems(ICollection<NetworkPreflightItem> items, SiteProfile profile, NetworkAdapterInfo? intranetAdapter)
    {
        var targets = RouteTargetHelper.GetEffectiveTargets(profile, intranetAdapter);
        if (targets.Count == 0 || intranetAdapter is null)
        {
            items.Add(new NetworkPreflightItem
            {
                Section = "路由",
                Title = "无法生成内网路由",
                Detail = "没有可用内网网段，也无法从当前内网网卡自动推导。",
                Severity = NetworkPreflightSeverity.Error
            });
            return;
        }

        var routeGateway = profile.IntranetAdapter.AddressMode == AdapterAddressMode.Static ? profile.IntranetAdapter.Gateway : string.Empty;
        foreach (var target in targets)
        {
            var severity = NetworkPreflightSeverity.Success;
            var warning = string.Empty;
            if (NetworkAddressHelper.TryGetCidrRange(target.Cidr, out _, out _, out var prefixLength) && prefixLength < 8)
            {
                severity = NetworkPreflightSeverity.Warning;
                warning = "范围很宽，可能误导公网流量；";
            }
            else if (!NetworkAddressHelper.IsPrivateCidr(target.Cidr))
            {
                severity = NetworkPreflightSeverity.Warning;
                warning = "不是常见私有网段，请确认这是现场内网地址；";
            }

            var canCreateRule = _routeService.TryCreateRule(target.Cidr, intranetAdapter, routeGateway, out var rule, out var error);
            var detail = canCreateRule
                ? $"{warning}将写入 {rule.Destination} MASK {rule.Mask} -> {rule.Gateway} IF {rule.InterfaceIndex} METRIC {rule.Metric}。"
                : $"{warning}{error}";
            items.Add(new NetworkPreflightItem
            {
                Section = "路由",
                Title = string.IsNullOrWhiteSpace(target.Notes) ? target.Cidr : $"{target.Cidr} · {target.Notes}",
                Detail = detail,
                Severity = canCreateRule ? severity : NetworkPreflightSeverity.Error
            });
        }
    }

    private static void AddMetricItems(
        ICollection<NetworkPreflightItem> items,
        SiteProfile profile,
        NetworkAdapterInfo? intranetAdapter,
        NetworkAdapterInfo? internetAdapter)
    {
        items.Add(new NetworkPreflightItem
        {
            Section = "优先级",
            Title = "默认出口固定为外网",
            Detail = $"{profile.InternetAdapter.AdapterName} 将设置较低 metric；{profile.IntranetAdapter.AdapterName} 将设置较高 metric。",
            Severity = internetAdapter is null || intranetAdapter is null ? NetworkPreflightSeverity.Error : NetworkPreflightSeverity.Success
        });

        if (intranetAdapter is not null)
        {
            items.Add(new NetworkPreflightItem
            {
                Section = "优先级",
                Title = "内网默认路由清理",
                Detail = $"启用后会按接口 {intranetAdapter.InterfaceIndex} 清理内网网卡上的 0.0.0.0/0 活动默认路由，并在路由守护中复查，避免公网流量被内网抢走。",
                Severity = NetworkPreflightSeverity.Info
            });
        }
    }

    private static void AddCheckTargetItems(ICollection<NetworkPreflightItem> items, SiteProfile profile)
    {
        items.Add(new NetworkPreflightItem
        {
            Section = "检测",
            Title = profile.NetworkMode == NetworkMode.Single ? "检测目标" : "内网检测目标",
            Detail = string.IsNullOrWhiteSpace(profile.IntranetCheckTarget) ? "未配置，启用后不会得到准确连通性提示。" : profile.IntranetCheckTarget,
            Severity = string.IsNullOrWhiteSpace(profile.IntranetCheckTarget) ? NetworkPreflightSeverity.Warning : NetworkPreflightSeverity.Success
        });

        if (profile.NetworkMode == NetworkMode.Dual)
        {
            items.Add(new NetworkPreflightItem
            {
                Section = "检测",
                Title = "外网检测目标",
                Detail = string.IsNullOrWhiteSpace(profile.InternetCheckTarget) ? "未配置，启用后不会得到准确外网提示。" : profile.InternetCheckTarget,
                Severity = string.IsNullOrWhiteSpace(profile.InternetCheckTarget) ? NetworkPreflightSeverity.Warning : NetworkPreflightSeverity.Success
            });
        }
    }

    private static string BlankToDash(string value) => string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
}

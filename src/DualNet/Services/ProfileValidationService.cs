using DualNet.Models;

namespace DualNet.Services;

public sealed class ProfileValidationService
{
    private readonly NetworkAdapterService _adapterService;

    public ProfileValidationService()
        : this(new NetworkAdapterService())
    {
    }

    public ProfileValidationService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public RouteOperationResult ValidateForEnable(SiteProfile profile)
    {
        var adapters = _adapterService.GetAdapters();
        var intranetResult = ValidateAdapterConfiguration(
            profile.NetworkMode == NetworkMode.Dual ? "内网" : "网卡",
            profile.IntranetAdapter,
            adapters);
        if (!intranetResult.Success)
        {
            return intranetResult;
        }

        if (profile.NetworkMode == NetworkMode.Dual)
        {
            var internetResult = ValidateAdapterConfiguration("外网", profile.InternetAdapter, adapters);
            if (!internetResult.Success)
            {
                return internetResult;
            }

            if (profile.IntranetAdapter.AdapterId == profile.InternetAdapter.AdapterId)
            {
                return new RouteOperationResult { Success = false, Message = "双网模式下内网网卡和外网网卡不能选择同一块网卡" };
            }

            var subnetResult = ValidateDualNetworkSubnet(profile, adapters);
            if (!subnetResult.Success)
            {
                return subnetResult;
            }

            if (string.IsNullOrWhiteSpace(profile.IntranetCidr))
            {
                var adapter = adapters.FirstOrDefault(item => item.Id == profile.IntranetAdapter.AdapterId);
                if (RouteTargetHelper.GetEffectiveTargets(profile, adapter).Count == 0)
                {
                    return new RouteOperationResult { Success = false, Message = "无法自动推导内网目标范围，请在高级选项中填写内网目标范围" };
                }
            }

            var routeTargetResult = ValidateRouteTargets(profile, adapters);
            if (!routeTargetResult.Success)
            {
                return routeTargetResult;
            }
        }

        var targetResult = ValidateCheckTargets(profile);
        if (!targetResult.Success)
        {
            return targetResult;
        }

        return new RouteOperationResult { Success = true, Message = "方案校验通过" };
    }

    private static RouteOperationResult ValidateAdapterConfiguration(
        string label,
        AdapterConfiguration configuration,
        IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (string.IsNullOrWhiteSpace(configuration.AdapterId) || string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return new RouteOperationResult { Success = false, Message = $"请先选择{label}网卡" };
        }

        var currentAdapter = adapters.FirstOrDefault(adapter => adapter.Id == configuration.AdapterId);
        if (currentAdapter is null)
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡当前不存在，请刷新后重新选择" };
        }

        if (!currentAdapter.IsConnected)
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡未连接，请检查网线或 Wi-Fi 状态" };
        }

        if (configuration.AddressMode == AdapterAddressMode.Dhcp)
        {
            if (!NetworkAddressHelper.IsValidIpv4(currentAdapter.IpAddress))
            {
                return new RouteOperationResult { Success = false, Message = $"{label}网卡当前未获取到有效 IPv4 地址" };
            }

            return new RouteOperationResult { Success = true, Message = $"{label}网卡使用 DHCP" };
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.IpAddress))
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡 IP 地址无效" };
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.SubnetMask))
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡子网掩码无效" };
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.Gateway))
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡默认网关无效" };
        }

        if (!NetworkAddressHelper.IsValidIpv4(configuration.PreferredDns))
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡首选 DNS 无效" };
        }

        if (!string.IsNullOrWhiteSpace(configuration.AlternateDns) && !NetworkAddressHelper.IsValidIpv4(configuration.AlternateDns))
        {
            return new RouteOperationResult { Success = false, Message = $"{label}网卡备用 DNS 无效" };
        }

        return new RouteOperationResult { Success = true, Message = $"{label}网卡静态配置有效" };
    }

    private static RouteOperationResult ValidateCheckTargets(SiteProfile profile)
    {
        var intranetLabel = profile.NetworkMode == NetworkMode.Dual ? "内网检测目标" : "检测目标";
        if (!ConnectionTargetHelper.IsSupportedTargetFormat(profile.IntranetCheckTarget, out var intranetMessage))
        {
            return new RouteOperationResult { Success = false, Message = $"{intranetLabel}格式无效：{intranetMessage}" };
        }

        if (profile.NetworkMode == NetworkMode.Dual &&
            !ConnectionTargetHelper.IsSupportedTargetFormat(profile.InternetCheckTarget, out var internetMessage))
        {
            return new RouteOperationResult { Success = false, Message = $"外网检测目标格式无效：{internetMessage}" };
        }

        return new RouteOperationResult { Success = true, Message = "检测目标格式有效" };
    }

    private static RouteOperationResult ValidateRouteTargets(SiteProfile profile, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        var intranetAdapter = adapters.FirstOrDefault(item => item.Id == profile.IntranetAdapter.AdapterId);
        var targets = RouteTargetHelper.GetEffectiveTargets(profile, intranetAdapter);
        if (targets.Count == 0)
        {
            return new RouteOperationResult { Success = false, Message = "请填写至少一条内网路由网段，或确保内网网卡能用于自动推导" };
        }

        foreach (var target in targets)
        {
            if (!NetworkAddressHelper.TryNormalizeCidr(target.Cidr, out _, out var message))
            {
                return new RouteOperationResult { Success = false, Message = $"{target.Cidr} 格式无效：{message}" };
            }
        }

        if (RouteTargetHelper.HasOverlappingTargets(targets, out var overlapMessage))
        {
            return new RouteOperationResult { Success = false, Message = overlapMessage };
        }

        if (RouteTargetHelper.HasTooBroadTarget(targets, out var broadMessage))
        {
            return new RouteOperationResult { Success = false, Message = broadMessage };
        }

        return new RouteOperationResult { Success = true, Message = "内网路由网段有效" };
    }

    private static RouteOperationResult ValidateDualNetworkSubnet(SiteProfile profile, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        var intranetRange = TryGetEffectiveRange(profile.IntranetAdapter, adapters, out var intranetStart, out var intranetEnd);
        var internetRange = TryGetEffectiveRange(profile.InternetAdapter, adapters, out var internetStart, out var internetEnd);
        if (!intranetRange || !internetRange)
        {
            return new RouteOperationResult { Success = true, Message = "网段冲突校验跳过" };
        }

        if (NetworkAddressHelper.AreRangesOverlapping(intranetStart, intranetEnd, internetStart, internetEnd))
        {
            return new RouteOperationResult { Success = false, Message = "内网和外网处于重叠网段，当前无法可靠分流，请调整其中一个网络地址段" };
        }

        return new RouteOperationResult { Success = true, Message = "网段校验通过" };
    }

    private static bool TryGetEffectiveRange(
        AdapterConfiguration configuration,
        IReadOnlyList<NetworkAdapterInfo> adapters,
        out uint start,
        out uint end)
    {
        var adapter = adapters.FirstOrDefault(item => item.Id == configuration.AdapterId);
        var ipAddress = configuration.AddressMode == AdapterAddressMode.Dhcp ? adapter?.IpAddress : configuration.IpAddress;
        var subnetMask = configuration.AddressMode == AdapterAddressMode.Dhcp ? adapter?.SubnetMask : configuration.SubnetMask;
        return NetworkAddressHelper.TryGetNetworkRange(ipAddress ?? string.Empty, subnetMask ?? string.Empty, out start, out end);
    }
}

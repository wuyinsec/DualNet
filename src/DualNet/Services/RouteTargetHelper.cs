using DualNet.Models;

namespace DualNet.Services;

public static class RouteTargetHelper
{
    public static IReadOnlyList<IntranetRouteTarget> GetExplicitTargets(SiteProfile profile)
    {
        var targets = profile.IntranetRouteTargets
            .Where(target => !string.IsNullOrWhiteSpace(target.Cidr))
            .Select(target => new IntranetRouteTarget
            {
                Cidr = target.Cidr.Trim(),
                Notes = target.Notes.Trim()
            })
            .ToList();

        if (targets.Count == 0 && !string.IsNullOrWhiteSpace(profile.IntranetCidr))
        {
            targets.Add(new IntranetRouteTarget
            {
                Cidr = profile.IntranetCidr.Trim(),
                Notes = "兼容旧版内网路由网段"
            });
        }

        return targets;
    }

    public static IReadOnlyList<IntranetRouteTarget> GetEffectiveTargets(SiteProfile profile, NetworkAdapterInfo? intranetAdapter)
    {
        var explicitTargets = GetExplicitTargets(profile);
        if (explicitTargets.Count > 0)
        {
            return explicitTargets;
        }

        if (intranetAdapter is not null &&
            NetworkAddressHelper.TryCreateCidr(intranetAdapter.IpAddress, intranetAdapter.SubnetMask, out var cidr))
        {
            return
            [
                new IntranetRouteTarget
                {
                    Cidr = cidr,
                    Notes = "根据内网网卡当前 IP 自动推导"
                }
            ];
        }

        return [];
    }

    public static string FormatForEdit(SiteProfile profile)
    {
        var targets = GetExplicitTargets(profile);
        return targets.Count == 0
            ? string.Empty
            : string.Join(Environment.NewLine, targets.Select(FormatLine));
    }

    public static bool TryParseEditText(string text, out List<IntranetRouteTarget> targets, out string message)
    {
        targets = [];
        message = string.Empty;

        foreach (var rawLine in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parts = line.Split('#', 2, StringSplitOptions.TrimEntries);
            var cidrText = parts[0].Trim();
            var notes = parts.Length > 1 ? parts[1].Trim() : string.Empty;
            if (!NetworkAddressHelper.TryNormalizeCidr(cidrText, out var normalizedCidr, out var error))
            {
                message = $"{cidrText}：{error}";
                return false;
            }

            if (targets.Any(target => string.Equals(target.Cidr, normalizedCidr, StringComparison.OrdinalIgnoreCase)))
            {
                message = $"{normalizedCidr} 重复填写";
                return false;
            }

            targets.Add(new IntranetRouteTarget
            {
                Cidr = normalizedCidr,
                Notes = notes
            });
        }

        return true;
    }

    public static bool HasOverlappingTargets(IReadOnlyList<IntranetRouteTarget> targets, out string message)
    {
        message = string.Empty;
        for (var i = 0; i < targets.Count; i++)
        {
            if (!NetworkAddressHelper.TryGetCidrRange(targets[i].Cidr, out var firstStart, out var firstEnd, out _))
            {
                continue;
            }

            for (var j = i + 1; j < targets.Count; j++)
            {
                if (!NetworkAddressHelper.TryGetCidrRange(targets[j].Cidr, out var secondStart, out var secondEnd, out _) ||
                    !NetworkAddressHelper.AreRangesOverlapping(firstStart, firstEnd, secondStart, secondEnd))
                {
                    continue;
                }

                message = $"{targets[i].Cidr} 与 {targets[j].Cidr} 存在重叠";
                return true;
            }
        }

        return false;
    }

    public static bool HasTooBroadTarget(IReadOnlyList<IntranetRouteTarget> targets, out string message)
    {
        message = string.Empty;
        foreach (var target in targets)
        {
            if (NetworkAddressHelper.TryGetCidrRange(target.Cidr, out _, out _, out var prefixLength) && prefixLength < 8)
            {
                message = $"{target.Cidr} 范围过宽，可能抢走公网流量";
                return true;
            }
        }

        return false;
    }

    public static string CreateSummary(SiteProfile profile)
    {
        var targets = GetExplicitTargets(profile);
        if (profile.NetworkMode == NetworkMode.Single)
        {
            return "单网模式不写入路由";
        }

        if (targets.Count == 0)
        {
            return "内网路由：自动推导";
        }

        return targets.Count == 1
            ? $"内网路由：{targets[0].Cidr}"
            : $"内网路由：{targets.Count} 条规则";
    }

    private static string FormatLine(IntranetRouteTarget target)
    {
        return string.IsNullOrWhiteSpace(target.Notes)
            ? target.Cidr
            : $"{target.Cidr} # {target.Notes}";
    }
}

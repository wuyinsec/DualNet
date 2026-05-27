using System.Diagnostics;
using DualNet.Models;

namespace DualNet.Services;

public sealed class EnvironmentRecommendationService
{
    private readonly NetworkAdapterService _adapterService;

    public EnvironmentRecommendationService()
        : this(new NetworkAdapterService())
    {
    }

    public EnvironmentRecommendationService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public EnvironmentRecommendationReport Analyze(IReadOnlyList<SiteProfile> profiles, string? currentProfileId)
    {
        var adapters = _adapterService.GetAdapters();
        var connectedAdapters = adapters.Where(adapter => adapter.IsConnected).ToList();
        var ssid = TryReadWifiSsid();
        var recommendations = profiles
            .Select(profile => ScoreProfile(profile, connectedAdapters, currentProfileId))
            .Where(recommendation => recommendation.Score > 0)
            .OrderByDescending(recommendation => recommendation.IsCurrent)
            .ThenByDescending(recommendation => recommendation.Score)
            .ThenBy(recommendation => recommendation.ProfileName)
            .Take(6)
            .ToList();

        if (recommendations.Count == 0)
        {
            recommendations.Add(new EnvironmentRecommendation
            {
                ProfileName = "未匹配到明显方案",
                CustomerName = "-",
                ModeText = "-",
                AdapterSummary = BuildAdapterEnvironmentText(connectedAdapters),
                Reason = "当前网卡名称、网关和 IP 网段与已有方案没有明显重合。",
                ActionHint = "先检查网卡连接，再到方案配置确认方案内容",
                Score = 0
            });
        }

        return new EnvironmentRecommendationReport
        {
            EnvironmentSummary = BuildEnvironmentSummary(connectedAdapters, ssid),
            Recommendations = recommendations
        };
    }

    private static EnvironmentRecommendation ScoreProfile(SiteProfile profile, IReadOnlyList<NetworkAdapterInfo> adapters, string? currentProfileId)
    {
        var reasons = new List<string>();
        var score = 0;
        foreach (var configuration in EnumerateConfigurations(profile))
        {
            var matchedAdapter = FindMatchedAdapter(configuration, adapters);
            if (matchedAdapter is not null)
            {
                score += 45;
                reasons.Add($"网卡匹配：{matchedAdapter.Name}");
            }

            if (HasNameHint(configuration, adapters))
            {
                score += 20;
                reasons.Add($"名称接近：{configuration.AdapterName}");
            }

            if (HasGatewayMatch(configuration, adapters))
            {
                score += 20;
                reasons.Add($"网关匹配：{configuration.Gateway}");
            }

            if (HasSubnetOverlap(configuration, adapters))
            {
                score += 15;
                reasons.Add("IP 网段重合");
            }
        }

        if (profile.NetworkMode == NetworkMode.Dual && adapters.Any(adapter => adapter.IsWireless && !string.IsNullOrWhiteSpace(adapter.Gateway)))
        {
            score += 5;
            reasons.Add("当前存在带网关的无线网卡");
        }

        var isCurrent = !string.IsNullOrWhiteSpace(currentProfileId) && profile.Id == currentProfileId;
        if (isCurrent)
        {
            score += 10;
            reasons.Add("当前使用中的方案");
        }

        return new EnvironmentRecommendation
        {
            ProfileId = profile.Id,
            ProfileName = string.IsNullOrWhiteSpace(profile.ProfileName) ? "未命名方案" : profile.ProfileName,
            CustomerName = string.IsNullOrWhiteSpace(profile.CustomerName) ? "-" : profile.CustomerName,
            ModeText = profile.NetworkMode == NetworkMode.Dual ? "双网模式" : "单网模式",
            AdapterSummary = BuildProfileAdapterSummary(profile),
            Reason = reasons.Count == 0 ? "无明显匹配依据" : string.Join("；", reasons.Distinct()),
            Score = Math.Min(score, 100),
            IsCurrent = isCurrent,
            ActionHint = isCurrent ? "当前已在使用此方案" : "需要时到方案配置中手动切换"
        };
    }

    private static IEnumerable<AdapterConfiguration> EnumerateConfigurations(SiteProfile profile)
    {
        yield return profile.IntranetAdapter;
        if (profile.NetworkMode == NetworkMode.Dual)
        {
            yield return profile.InternetAdapter;
        }
    }

    private static NetworkAdapterInfo? FindMatchedAdapter(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (!string.IsNullOrWhiteSpace(configuration.AdapterId))
        {
            var byId = adapters.FirstOrDefault(adapter => adapter.Id == configuration.AdapterId);
            if (byId is not null)
            {
                return byId;
            }
        }

        return null;
    }

    private static bool HasNameHint(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (string.IsNullOrWhiteSpace(configuration.AdapterName))
        {
            return false;
        }

        return adapters.Any(adapter =>
            ContainsIgnoreCase(adapter.Name, configuration.AdapterName) ||
            ContainsIgnoreCase(configuration.AdapterName, adapter.Name) ||
            ContainsIgnoreCase(adapter.Description, configuration.AdapterName));
    }

    private static bool HasGatewayMatch(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (string.IsNullOrWhiteSpace(configuration.Gateway))
        {
            return false;
        }

        return adapters.Any(adapter => string.Equals(adapter.Gateway, configuration.Gateway, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasSubnetOverlap(AdapterConfiguration configuration, IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (!NetworkAddressHelper.TryGetNetworkRange(configuration.IpAddress, configuration.SubnetMask, out var configStart, out var configEnd))
        {
            return false;
        }

        return adapters.Any(adapter =>
            NetworkAddressHelper.TryGetNetworkRange(adapter.IpAddress, adapter.SubnetMask, out var adapterStart, out var adapterEnd) &&
            NetworkAddressHelper.AreRangesOverlapping(configStart, configEnd, adapterStart, adapterEnd));
    }

    private static string BuildEnvironmentSummary(IReadOnlyList<NetworkAdapterInfo> connectedAdapters, string ssid)
    {
        var adapterText = BuildAdapterEnvironmentText(connectedAdapters);
        return string.IsNullOrWhiteSpace(ssid)
            ? adapterText
            : $"{adapterText}；Wi-Fi SSID：{ssid}";
    }

    private static string BuildAdapterEnvironmentText(IReadOnlyList<NetworkAdapterInfo> connectedAdapters)
    {
        if (connectedAdapters.Count == 0)
        {
            return "当前没有已连接网卡";
        }

        return string.Join("；", connectedAdapters.Select(adapter =>
        {
            var ip = string.IsNullOrWhiteSpace(adapter.IpAddress) ? "无 IPv4" : adapter.IpAddress;
            var gateway = string.IsNullOrWhiteSpace(adapter.Gateway) ? "无网关" : adapter.Gateway;
            return $"{adapter.Name} / {ip} / {gateway}";
        }));
    }

    private static string BuildProfileAdapterSummary(SiteProfile profile)
    {
        if (profile.NetworkMode == NetworkMode.Single)
        {
            return $"网卡：{FallbackName(profile.IntranetAdapter)}";
        }

        return $"内网：{FallbackName(profile.IntranetAdapter)}；外网：{FallbackName(profile.InternetAdapter)}";
    }

    private static string FallbackName(AdapterConfiguration configuration) =>
        string.IsNullOrWhiteSpace(configuration.AdapterName) ? "未配置" : configuration.AdapterName;

    private static bool ContainsIgnoreCase(string value, string candidate) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(candidate) &&
        value.Contains(candidate, StringComparison.OrdinalIgnoreCase);

    private static string TryReadWifiSsid()
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = "wlan show interfaces",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return string.Empty;
            }

            if (!process.WaitForExit(2000))
            {
                process.Kill(true);
                return string.Empty;
            }

            if (process.ExitCode != 0)
            {
                return string.Empty;
            }

            while (!process.StandardOutput.EndOfStream)
            {
                var line = process.StandardOutput.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(line) ||
                    line.StartsWith("BSSID", StringComparison.OrdinalIgnoreCase) ||
                    !line.StartsWith("SSID", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var separatorIndex = line.IndexOf(':');
                if (separatorIndex >= 0 && separatorIndex + 1 < line.Length)
                {
                    return line[(separatorIndex + 1)..].Trim();
                }
            }
        }
        catch
        {
            return string.Empty;
        }

        return string.Empty;
    }
}

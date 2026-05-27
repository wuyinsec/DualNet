using System.Diagnostics;
using System.Globalization;
using System.Net;
using DualNet.Models;

namespace DualNet.Services;

public sealed class RouteService
{
    private readonly NetworkAdapterService _adapterService;

    public RouteService()
        : this(new NetworkAdapterService())
    {
    }

    public RouteService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public RouteOperationResult ApplyRoute(string intranetCidr, NetworkAdapterInfo intranetAdapter, string routeGateway = "")
    {
        if (!TryCreateRule(intranetCidr, intranetAdapter, routeGateway, out var rule, out var error))
        {
            return new RouteOperationResult { Success = false, Message = error };
        }

        var addResult = ExecuteRouteCommand("ADD", rule);
        if (addResult.Success || !IsRouteAlreadyExists(addResult.Message))
        {
            return addResult;
        }

        var originalRoute = FindActiveRoute(rule.Destination, rule.Mask);
        var changedRule = MarkAsExisting(rule, originalRoute);
        var changeResult = ExecuteRouteCommand("CHANGE", changedRule);
        return changeResult.Success
            ? new RouteOperationResult { Success = true, Message = "目标路由已存在，已更新到当前内网网卡", Rule = changedRule }
            : new RouteOperationResult { Success = false, Message = $"目标路由已存在，但更新失败：{changeResult.Message}", Rule = changedRule };
    }

    public RouteOperationResult ApplyRoutes(IEnumerable<string> intranetCidrs, NetworkAdapterInfo intranetAdapter, string routeGateway = "")
    {
        var appliedRules = new List<RouteRule>();
        var cidrs = intranetCidrs.Where(cidr => !string.IsNullOrWhiteSpace(cidr)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (cidrs.Count == 0)
        {
            return new RouteOperationResult { Success = false, Message = "没有可应用的内网路由规则" };
        }

        foreach (var cidr in cidrs)
        {
            var result = ApplyRoute(cidr, intranetAdapter, routeGateway);
            if (!result.Success)
            {
                foreach (var rule in appliedRules.AsEnumerable().Reverse())
                {
                    RemoveRoute(rule);
                }

                return new RouteOperationResult
                {
                    Success = false,
                    Message = $"{cidr} 应用失败：{result.Message}",
                    Rule = result.Rule,
                    Rules = appliedRules
                };
            }

            if (result.Rule is not null)
            {
                appliedRules.Add(result.Rule);
            }
        }

        return new RouteOperationResult
        {
            Success = true,
            Message = appliedRules.Count == 1 ? "内网路由已应用" : $"已应用 {appliedRules.Count} 条内网路由",
            Rule = appliedRules.FirstOrDefault(),
            Rules = appliedRules
        };
    }

    public RouteOperationResult RemoveRoute(RouteRule rule)
    {
        if (rule.ExistedBeforeApply)
        {
            if (CanRestoreExistingRoute(rule))
            {
                var restoreRule = CreateOriginalRouteRule(rule);
                var restoreResult = ExecuteRouteCommand("CHANGE", restoreRule);
                return restoreResult.Success
                    ? new RouteOperationResult
                    {
                        Success = true,
                        Message = "目标路由在启用前已存在，已恢复原网关、接口和跃点数",
                        Rule = rule
                    }
                    : new RouteOperationResult
                    {
                        Success = false,
                        Message = $"目标路由在启用前已存在，但恢复原路由失败：{restoreResult.Message}",
                        Rule = rule
                    };
            }

            return new RouteOperationResult
            {
                Success = true,
                Message = "目标路由在启用前已存在，未找到完整原始快照，关闭时已保留该路由",
                Rule = rule
            };
        }

        var result = ExecuteRouteCommand("DELETE", rule);
        if (!result.Success && IsRouteNotFound(result.Message))
        {
            return new RouteOperationResult
            {
                Success = true,
                Message = "目标路由当前不存在，已按已清理处理",
                Rule = rule
            };
        }

        return result;
    }

    public RouteOperationResult RemoveRoutes(IEnumerable<RouteRule> rules)
    {
        var success = true;
        var messages = new List<string>();
        var removedRules = new List<RouteRule>();
        foreach (var rule in rules)
        {
            var result = RemoveRoute(rule);
            success &= result.Success;
            messages.Add($"{rule.Destination}/{rule.Mask}：{result.Message}");
            removedRules.Add(rule);
        }

        return new RouteOperationResult
        {
            Success = success,
            Message = messages.Count == 0 ? "没有需要清理的路由" : string.Join("；", messages),
            Rule = removedRules.FirstOrDefault(),
            Rules = removedRules
        };
    }

    public RouteOperationResult RemoveDefaultRoute(NetworkAdapterInfo adapter)
    {
        if (adapter.InterfaceIndex <= 0)
        {
            return new RouteOperationResult { Success = true, Message = "内网网卡当前没有可删除的默认路由" };
        }

        var candidates = FindDefaultRoutesForAdapter(adapter)
            .GroupBy(snapshot => NormalizeRouteGateway(snapshot.Gateway), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(snapshot => snapshot.Metric).First())
            .ToList();

        if (candidates.Count == 0 && !string.IsNullOrWhiteSpace(adapter.Gateway))
        {
            candidates.Add(new RouteSnapshot(
                NormalizeRouteGateway(adapter.Gateway),
                adapter.IpAddress,
                adapter.InterfaceIndex,
                adapter.InterfaceMetric ?? 0));
        }

        if (candidates.Count == 0)
        {
            return new RouteOperationResult { Success = true, Message = "内网网卡当前没有活动默认路由，无需清理" };
        }

        var messages = new List<string>();
        var success = true;
        foreach (var route in candidates)
        {
            var result = DeleteDefaultRoute(adapter.InterfaceIndex, route.Gateway);
            success &= result.Success;
            messages.Add($"0.0.0.0/0 -> {route.Gateway}：{result.Message}");
        }

        var remaining = FindDefaultRoutesForAdapter(adapter);
        if (remaining.Count > 0)
        {
            return new RouteOperationResult
            {
                Success = false,
                Message = $"内网默认路由仍存在：{DescribeRoutes(remaining)}。{string.Join("；", messages)}"
            };
        }

        return new RouteOperationResult
        {
            Success = success,
            Message = success
                ? $"已清理 {candidates.Count} 条内网默认路由，公网默认流量不会走内网"
                : string.Join("；", messages)
        };
    }

    public bool HasActiveDefaultRoute(NetworkAdapterInfo adapter)
    {
        if (adapter.InterfaceIndex <= 0)
        {
            return false;
        }

        return FindDefaultRoutesForAdapter(adapter).Count > 0;
    }

    public bool TryCreateRule(
        string intranetCidr,
        NetworkAdapterInfo intranetAdapter,
        string routeGateway,
        out RouteRule rule,
        out string error)
    {
        rule = new RouteRule();
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(intranetCidr))
        {
            if (!NetworkAddressHelper.TryCreateCidr(intranetAdapter.IpAddress, intranetAdapter.SubnetMask, out intranetCidr))
            {
                error = "无法自动推导内网目标范围，请在高级选项中填写内网目标范围";
                return false;
            }
        }

        var gateway = string.IsNullOrWhiteSpace(routeGateway) ? intranetAdapter.Gateway : routeGateway.Trim();
        if (string.IsNullOrWhiteSpace(gateway))
        {
            error = "内网网卡缺少 IPv4 网关，暂时无法生成静态路由";
            return false;
        }

        if (!IPAddress.TryParse(gateway, out var parsedGateway) || parsedGateway.GetAddressBytes().Length != 4)
        {
            error = "内网路由网关格式无效";
            return false;
        }

        if (intranetAdapter.InterfaceIndex <= 0)
        {
            error = "内网网卡缺少接口索引";
            return false;
        }

        if (!NetworkAddressHelper.TryParseCidr(intranetCidr, out var destination, out var mask, out _, out _))
        {
            error = "内网网段格式无效，请使用类似 192.168.10.0/24 的格式";
            return false;
        }

        rule = new RouteRule
        {
            Destination = destination,
            Mask = mask,
            Gateway = gateway,
            InterfaceIndex = intranetAdapter.InterfaceIndex,
            Metric = 1
        };
        return true;
    }

    private static RouteOperationResult ExecuteRouteCommand(string action, RouteRule rule)
    {
        var arguments = action == "DELETE"
            ? $"{rule.Destination} MASK {rule.Mask} {rule.Gateway}"
            : $"{rule.Destination} MASK {rule.Mask} {rule.Gateway} IF {rule.InterfaceIndex} METRIC {rule.Metric}";

        var startInfo = new ProcessStartInfo
        {
            FileName = "route",
            Arguments = $"{action} {arguments}",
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
                return new RouteOperationResult { Success = false, Message = "无法启动 route 命令", Rule = rule };
            }

            if (!process.WaitForExit(15000))
            {
                process.Kill(true);
                return new RouteOperationResult { Success = false, Message = "route 命令执行超时", Rule = rule };
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            var message = string.IsNullOrWhiteSpace(error) ? output : error;
            return new RouteOperationResult
            {
                Success = process.ExitCode == 0,
                Message = string.IsNullOrWhiteSpace(message) ? "route 命令已执行" : message.Trim(),
                Rule = rule
            };
        }
        catch (Exception ex)
        {
            return new RouteOperationResult { Success = false, Message = ex.Message, Rule = rule };
        }
    }

    private static RouteOperationResult ExecuteNetshCommand(string arguments)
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
            return new RouteOperationResult
            {
                Success = process.ExitCode == 0,
                Message = string.IsNullOrWhiteSpace(message) ? "netsh 命令已执行" : message.Trim()
            };
        }
        catch (Exception ex)
        {
            return new RouteOperationResult { Success = false, Message = ex.Message };
        }
    }

    private static RouteOperationResult DeleteDefaultRoute(int interfaceIndex, string gateway)
    {
        var normalizedGateway = NormalizeRouteGateway(gateway);
        var netshResult = ExecuteNetshCommand($"interface ipv4 delete route 0.0.0.0/0 interface={interfaceIndex} nexthop={normalizedGateway} store=active");
        if (netshResult.Success)
        {
            return new RouteOperationResult { Success = true, Message = "默认路由已删除或本就不存在" };
        }

        var interfaceResult = ExecuteNetshCommand($"interface ipv4 delete route 0.0.0.0/0 interface={interfaceIndex} store=active");
        if (interfaceResult.Success || IsRouteNotFound(interfaceResult.Message))
        {
            return new RouteOperationResult { Success = true, Message = "默认路由已删除或本就不存在" };
        }

        return new RouteOperationResult
        {
            Success = false,
            Message = $"按网关删除失败：{netshResult.Message}；按接口删除失败：{interfaceResult.Message}"
        };
    }

    private static bool IsRouteAlreadyExists(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("object already exists", StringComparison.OrdinalIgnoreCase)
            || message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
            || message.Contains("对象已存在", StringComparison.OrdinalIgnoreCase)
            || message.Contains("已存在", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRouteNotFound(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        return message.Contains("找不到元素", StringComparison.OrdinalIgnoreCase)
            || message.Contains("未找到", StringComparison.OrdinalIgnoreCase)
            || message.Contains("not found", StringComparison.OrdinalIgnoreCase)
            || message.Contains("The object was not found", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Element not found", StringComparison.OrdinalIgnoreCase);
    }

    private RouteSnapshot? FindActiveRoute(string destination, string mask)
    {
        return FindActiveRoutes(destination, mask)
            .OrderBy(candidate => candidate.Metric)
            .FirstOrDefault(candidate => candidate.InterfaceIndex is not null);
    }

    private IReadOnlyList<RouteSnapshot> FindDefaultRoutesForAdapter(NetworkAdapterInfo adapter)
    {
        return FindActiveRoutes("0.0.0.0", "0.0.0.0")
            .Where(snapshot => IsRouteOnAdapter(snapshot, adapter))
            .ToList();
    }

    private IReadOnlyList<RouteSnapshot> FindActiveRoutes(string destination, string mask)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "route",
            Arguments = "print -4",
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
                return [];
            }

            if (!process.WaitForExit(15000))
            {
                process.Kill(true);
                return [];
            }

            var output = process.StandardOutput.ReadToEnd();
            return ParseActiveRoutes(output, destination, mask);
        }
        catch
        {
            return [];
        }
    }

    private IReadOnlyList<RouteSnapshot> ParseActiveRoutes(string output, string destination, string mask)
    {
        var adapters = _adapterService.GetAdapters();
        var candidates = new List<RouteSnapshot>();

        foreach (var line in output.Split(Environment.NewLine))
        {
            var trimmed = line.Trim();
            var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length < 5 ||
                !string.Equals(parts[0], destination, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(parts[1], mask, StringComparison.OrdinalIgnoreCase) ||
                !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var metric))
            {
                continue;
            }

            var adapter = adapters.FirstOrDefault(item => string.Equals(item.IpAddress, parts[3], StringComparison.OrdinalIgnoreCase));
            candidates.Add(new RouteSnapshot(
                parts[2].Equals("On-link", StringComparison.OrdinalIgnoreCase) ? "0.0.0.0" : parts[2],
                parts[3],
                adapter?.InterfaceIndex,
                metric));
        }

        return candidates;
    }

    private static bool IsRouteOnAdapter(RouteSnapshot snapshot, NetworkAdapterInfo adapter)
    {
        var matchedByIndex = adapter.InterfaceIndex > 0 && snapshot.InterfaceIndex == adapter.InterfaceIndex;
        var matchedByAddress = !string.IsNullOrWhiteSpace(adapter.IpAddress) &&
            string.Equals(snapshot.InterfaceAddress, adapter.IpAddress, StringComparison.OrdinalIgnoreCase);
        var matchedByGateway = snapshot.InterfaceIndex is null &&
            !string.IsNullOrWhiteSpace(adapter.Gateway) &&
            string.Equals(snapshot.Gateway, NormalizeRouteGateway(adapter.Gateway), StringComparison.OrdinalIgnoreCase);

        return matchedByIndex || matchedByAddress || matchedByGateway;
    }

    private static string NormalizeRouteGateway(string gateway)
    {
        return IsOnLinkGateway(gateway) ? "0.0.0.0" : gateway.Trim();
    }

    private static bool IsOnLinkGateway(string gateway)
    {
        return string.IsNullOrWhiteSpace(gateway) ||
            gateway.Equals("On-link", StringComparison.OrdinalIgnoreCase) ||
            gateway.Equals("在链路上", StringComparison.OrdinalIgnoreCase) ||
            gateway.Equals("0.0.0.0", StringComparison.OrdinalIgnoreCase);
    }

    private static string DescribeRoutes(IEnumerable<RouteSnapshot> routes)
    {
        return string.Join("；", routes.Select(route =>
            $"0.0.0.0/0 -> {route.Gateway} IF {route.InterfaceIndex?.ToString(CultureInfo.InvariantCulture) ?? route.InterfaceAddress} metric {route.Metric}"));
    }

    private static bool CanRestoreExistingRoute(RouteRule rule)
    {
        return !string.IsNullOrWhiteSpace(rule.OriginalGateway) &&
            rule.OriginalInterfaceIndex is > 0 &&
            rule.OriginalMetric is > 0;
    }

    private static RouteRule CreateOriginalRouteRule(RouteRule rule)
    {
        return new RouteRule
        {
            Destination = rule.Destination,
            Mask = rule.Mask,
            Gateway = rule.OriginalGateway,
            InterfaceIndex = rule.OriginalInterfaceIndex!.Value,
            Metric = rule.OriginalMetric!.Value,
            ExistedBeforeApply = true,
            OriginalGateway = rule.OriginalGateway,
            OriginalInterfaceAddress = rule.OriginalInterfaceAddress,
            OriginalInterfaceIndex = rule.OriginalInterfaceIndex,
            OriginalMetric = rule.OriginalMetric
        };
    }

    private static RouteRule MarkAsExisting(RouteRule rule, RouteSnapshot? originalRoute)
    {
        return new RouteRule
        {
            Destination = rule.Destination,
            Mask = rule.Mask,
            Gateway = rule.Gateway,
            InterfaceIndex = rule.InterfaceIndex,
            Metric = rule.Metric,
            ExistedBeforeApply = true,
            OriginalGateway = originalRoute?.Gateway ?? string.Empty,
            OriginalInterfaceAddress = originalRoute?.InterfaceAddress ?? string.Empty,
            OriginalInterfaceIndex = originalRoute?.InterfaceIndex,
            OriginalMetric = originalRoute?.Metric
        };
    }

    private sealed record RouteSnapshot(string Gateway, string InterfaceAddress, int? InterfaceIndex, int Metric);
}

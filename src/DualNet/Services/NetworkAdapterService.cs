using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using DualNet.Models;

namespace DualNet.Services;

public sealed class NetworkAdapterService
{
    public IReadOnlyList<NetworkAdapterInfo> GetAdapters()
    {
        var interfaceMetrics = ReadInterfaceMetrics();
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Where(adapter => adapter.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .Select(adapter => CreateAdapterInfo(adapter, interfaceMetrics))
            .OrderByDescending(adapter => adapter.IsConnected)
            .ThenByDescending(adapter => adapter.IsWireless)
            .ThenBy(adapter => adapter.Name)
            .ToList();
    }

    private static NetworkAdapterInfo CreateAdapterInfo(NetworkInterface adapter, IReadOnlyDictionary<int, int> interfaceMetrics)
    {
        var properties = adapter.GetIPProperties();
        var ipv4Properties = properties.GetIPv4Properties();
        var interfaceIndex = ipv4Properties?.Index ?? 0;
        var ipv4Address = properties.UnicastAddresses
            .FirstOrDefault(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
            ?.Address;
        var ipv4Info = properties.UnicastAddresses
            .FirstOrDefault(address => address.Address.AddressFamily == AddressFamily.InterNetwork);
        var gateway = properties.GatewayAddresses
            .FirstOrDefault(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
            ?.Address
            .ToString() ?? string.Empty;
        var dnsServers = properties.DnsAddresses
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork)
            .Select(address => address.ToString())
            .ToList();

        return new NetworkAdapterInfo
        {
            Id = adapter.Id,
            Name = adapter.Name,
            Description = adapter.Description,
            IpAddress = ipv4Address?.ToString() ?? string.Empty,
            SubnetMask = ipv4Info?.IPv4Mask?.ToString() ?? string.Empty,
            Gateway = gateway,
            DnsServers = dnsServers,
            InterfaceIndex = interfaceIndex,
            InterfaceMetric = interfaceMetrics.TryGetValue(interfaceIndex, out var metric) ? metric : null,
            IsConnected = adapter.OperationalStatus == OperationalStatus.Up,
            IsWireless = adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211,
            IsDhcpEnabled = ipv4Properties?.IsDhcpEnabled ?? false
        };
    }

    private static IReadOnlyDictionary<int, int> ReadInterfaceMetrics()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh",
            Arguments = "interface ipv4 show interfaces",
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
                return new Dictionary<int, int>();
            }

            if (!process.WaitForExit(3000))
            {
                process.Kill(true);
                return new Dictionary<int, int>();
            }

            if (process.ExitCode != 0)
            {
                return new Dictionary<int, int>();
            }

            var metrics = new Dictionary<int, int>();
            while (!process.StandardOutput.EndOfStream)
            {
                var line = process.StandardOutput.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    int.TryParse(parts[0], out var index) &&
                    int.TryParse(parts[1], out var metric))
                {
                    metrics[index] = metric;
                }
            }

            return metrics;
        }
        catch
        {
            return new Dictionary<int, int>();
        }
    }
}

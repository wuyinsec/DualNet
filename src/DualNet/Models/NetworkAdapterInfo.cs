namespace DualNet.Models;

public sealed class NetworkAdapterInfo
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string SubnetMask { get; init; } = string.Empty;
    public string Gateway { get; init; } = string.Empty;
    public IReadOnlyList<string> DnsServers { get; init; } = [];
    public int InterfaceIndex { get; init; }
    public int? InterfaceMetric { get; init; }
    public bool IsConnected { get; init; }
    public bool IsWireless { get; init; }
    public bool IsDhcpEnabled { get; init; }
}

namespace DualNet.Models;

public sealed class SiteProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ProfileName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public NetworkMode NetworkMode { get; set; } = NetworkMode.Dual;
    public string IntranetCidr { get; set; } = string.Empty;
    public List<IntranetRouteTarget> IntranetRouteTargets { get; set; } = [];
    public AdapterConfiguration IntranetAdapter { get; set; } = new();
    public AdapterConfiguration InternetAdapter { get; set; } = new();
    public string IntranetCheckTarget { get; set; } = "10.1.1.1";
    public string InternetCheckTarget { get; set; } = "223.5.5.5";
    public string Notes { get; set; } = string.Empty;
    public DateTimeOffset? LastUsedAt { get; set; }
    public bool IsLocked { get; set; }

    // Kept for compatibility with early lightweight profile files.
    public string IntranetAdapterId
    {
        get => IntranetAdapter.AdapterId;
        set => IntranetAdapter.AdapterId = value;
    }

    public string InternetAdapterId
    {
        get => InternetAdapter.AdapterId;
        set => InternetAdapter.AdapterId = value;
    }
}

public enum NetworkMode
{
    Dual = 0,
    Single = 1
}

public enum AdapterAddressMode
{
    Dhcp,
    Static
}

public sealed class IntranetRouteTarget
{
    public string Cidr { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

public sealed class AdapterConfiguration
{
    public string AdapterId { get; set; } = string.Empty;
    public string AdapterName { get; set; } = string.Empty;
    public AdapterAddressMode AddressMode { get; set; } = AdapterAddressMode.Dhcp;
    public string IpAddress { get; set; } = string.Empty;
    public string SubnetMask { get; set; } = string.Empty;
    public string Gateway { get; set; } = string.Empty;
    public string PreferredDns { get; set; } = string.Empty;
    public string AlternateDns { get; set; } = string.Empty;
    public int? InterfaceMetric { get; set; }
}

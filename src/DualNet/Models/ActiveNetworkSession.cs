namespace DualNet.Models;

public sealed class ActiveNetworkSession
{
    public string ProfileId { get; set; } = string.Empty;
    public NetworkMode NetworkMode { get; set; }
    public DateTimeOffset AppliedAt { get; set; } = DateTimeOffset.Now;
    public bool RestoreAdaptersOnClose { get; set; } = true;
    public RouteRule? AppliedRouteRule { get; set; }
    public List<RouteRule> AppliedRouteRules { get; set; } = [];
    public AdapterConfiguration? OriginalIntranetAdapter { get; set; }
    public AdapterConfiguration? OriginalInternetAdapter { get; set; }
}

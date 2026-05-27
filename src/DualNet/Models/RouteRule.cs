namespace DualNet.Models;

public sealed class RouteRule
{
    public string Destination { get; init; } = string.Empty;
    public string Mask { get; init; } = string.Empty;
    public string Gateway { get; init; } = string.Empty;
    public int InterfaceIndex { get; init; }
    public int Metric { get; init; } = 1;
    public bool ExistedBeforeApply { get; init; }
    public string OriginalGateway { get; init; } = string.Empty;
    public string OriginalInterfaceAddress { get; init; } = string.Empty;
    public int? OriginalInterfaceIndex { get; init; }
    public int? OriginalMetric { get; init; }
}

namespace DualNet.Models;

public sealed class ConnectivityMonitorResult
{
    public string Name { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public string AdapterName { get; init; } = string.Empty;
    public string AdapterIp { get; init; } = string.Empty;
    public string Gateway { get; init; } = string.Empty;
    public string Target { get; init; } = string.Empty;
    public string TargetKind { get; init; } = string.Empty;
    public string LatencyText { get; init; } = string.Empty;
    public string FailureReason { get; init; } = string.Empty;
    public string Suggestion { get; init; } = string.Empty;
    public bool IsSuccess { get; init; }
}

public sealed class NetworkProbeResult
{
    public string TargetKind { get; init; } = string.Empty;
    public string LatencyText { get; init; } = string.Empty;
    public string FailureReason { get; init; } = string.Empty;
    public bool IsSuccess { get; init; }
}

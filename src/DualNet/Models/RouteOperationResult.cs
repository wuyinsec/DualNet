namespace DualNet.Models;

public sealed class RouteOperationResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public RouteRule? Rule { get; init; }
    public List<RouteRule> Rules { get; init; } = [];
}

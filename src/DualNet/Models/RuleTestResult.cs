namespace DualNet.Models;

public sealed class RuleTestResult
{
    public string Target { get; init; } = string.Empty;
    public string Rule { get; init; } = string.Empty;
    public string Adapter { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
}

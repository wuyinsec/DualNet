namespace DualNet.Models;

public sealed class DebugLogEntry
{
    public DateTimeOffset Time { get; init; } = DateTimeOffset.Now;
    public string Type { get; init; } = string.Empty;
    public string Target { get; init; } = string.Empty;
    public string Rule { get; init; } = string.Empty;
    public string Adapter { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public string DisplayTime => Time.ToLocalTime().ToString("HH:mm:ss");
}

namespace DualNet.Models;

public sealed class ConnectionCheckResult
{
    public ConnectionState IntranetState { get; init; }
    public ConnectionState InternetState { get; init; }
    public string Message { get; init; } = string.Empty;
}

public enum ConnectionState
{
    NotConfigured,
    Checking,
    Normal,
    Failed
}

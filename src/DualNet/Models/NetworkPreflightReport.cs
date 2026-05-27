namespace DualNet.Models;

public sealed class NetworkPreflightReport
{
    public string Title { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public List<NetworkPreflightItem> Items { get; init; } = [];

    public bool HasWarnings => Items.Any(item => item.Severity == NetworkPreflightSeverity.Warning);
    public bool HasErrors => Items.Any(item => item.Severity == NetworkPreflightSeverity.Error);
}

public sealed class NetworkPreflightItem
{
    public string Section { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public NetworkPreflightSeverity Severity { get; init; } = NetworkPreflightSeverity.Info;

    public string SeverityText => Severity switch
    {
        NetworkPreflightSeverity.Success => "正常",
        NetworkPreflightSeverity.Warning => "注意",
        NetworkPreflightSeverity.Error => "风险",
        _ => "信息"
    };
}

public enum NetworkPreflightSeverity
{
    Info,
    Success,
    Warning,
    Error
}

namespace DualNet.ViewModels;

public sealed class SiteProfileViewModel
{
    public string Id { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string IntranetCidr { get; init; } = string.Empty;
    public string LastUsedText { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public string ModeText { get; init; } = string.Empty;
    public string AdapterSummary { get; init; } = string.Empty;
    public string RouteSummary { get; init; } = string.Empty;
    public string GroupName { get; init; } = string.Empty;
    public string LockText { get; init; } = string.Empty;
    public bool IsCurrent { get; init; }
    public bool IsLocked { get; init; }
    public bool IsSelected { get; set; }
}

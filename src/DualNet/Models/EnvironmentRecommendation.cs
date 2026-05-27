namespace DualNet.Models;

public sealed class EnvironmentRecommendationReport
{
    public string EnvironmentSummary { get; init; } = string.Empty;
    public IReadOnlyList<EnvironmentRecommendation> Recommendations { get; init; } = [];
}

public sealed class EnvironmentRecommendation
{
    public string ProfileId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string ModeText { get; init; } = string.Empty;
    public string AdapterSummary { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string ActionHint { get; init; } = string.Empty;
    public int Score { get; init; }
    public bool IsCurrent { get; init; }

    public string ScoreText => Score switch
    {
        >= 80 => "高",
        >= 50 => "中",
        > 0 => "低",
        _ => "-"
    };
    public string CurrentText => IsCurrent ? "当前" : string.Empty;
}

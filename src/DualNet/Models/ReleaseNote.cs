namespace DualNet.Models;

public sealed class ReleaseNote
{
    public string Version { get; init; } = string.Empty;
    public string Date { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<string> Items { get; init; } = [];
}

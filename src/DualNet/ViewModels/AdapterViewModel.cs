namespace DualNet.ViewModels;

public sealed class AdapterViewModel
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public string Glyph { get; init; } = string.Empty;
    public string Gateway { get; init; } = string.Empty;
    public int InterfaceIndex { get; init; }
    public bool IsPlaceholder { get; init; }
}

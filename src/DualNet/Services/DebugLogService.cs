using DualNet.Models;

namespace DualNet.Services;

public sealed class DebugLogService
{
    private readonly List<DebugLogEntry> _entries = [];
    private const int MaxEntries = 500;

    public static DebugLogService Instance { get; } = new();

    public bool IsEnabled { get; private set; }

    public event EventHandler? Changed;

    public IReadOnlyList<DebugLogEntry> Entries => _entries;

    public void SetEnabled(bool isEnabled)
    {
        IsEnabled = isEnabled;
        AddSystem($"调试模式已{(isEnabled ? "开启" : "关闭")}");
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Add(string type, string target, string rule, string adapter, string status, string detail)
    {
        if (!IsEnabled)
        {
            return;
        }

        _entries.Insert(0, new DebugLogEntry
        {
            Type = type,
            Target = target,
            Rule = rule,
            Adapter = adapter,
            Status = status,
            Detail = detail
        });

        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _entries.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void AddSystem(string detail)
    {
        _entries.Insert(0, new DebugLogEntry
        {
            Type = "系统",
            Target = "DualNet",
            Rule = "-",
            Adapter = "-",
            Status = "信息",
            Detail = detail
        });
    }
}

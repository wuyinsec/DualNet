using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.IO;
using DualNet.Services;
using WpfBrush = System.Windows.Media.Brush;
using WpfClipboard = System.Windows.Clipboard;
using Win32SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace DualNet.Views;

public partial class DebugLogWindow : Window
{
    private readonly SiteProfileStore _profileStore = new();
    private readonly RuleTestService _ruleTestService = new();
    private readonly NetworkDiagnosticsService _diagnosticsService = new();
    private readonly DebugLogService _debugLogService = DebugLogService.Instance;
    private string _lastSnapshot = string.Empty;
    private string _previousSnapshot = string.Empty;

    public DebugLogWindow()
    {
        InitializeComponent();
        _debugLogService.Changed += OnLogChanged;
        RefreshLogs();
    }

    private void OnLogChanged(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(RefreshLogs);
    }

    private void RefreshLogs()
    {
        LogGrid.ItemsSource = null;
        LogGrid.ItemsSource = _debugLogService.Entries.ToList();
        StatusText.Text = _debugLogService.IsEnabled ? $"调试模式已开启，共 {_debugLogService.Entries.Count} 条日志" : "调试模式未开启，规则测试仍可手动使用";
        DebugStatusText.Text = _debugLogService.IsEnabled ? "调试模式：已开启" : "调试模式：已关闭";
        DebugStatusText.Foreground = _debugLogService.IsEnabled
            ? (WpfBrush)FindResource("AccentBrush")
            : (WpfBrush)FindResource("TextMutedBrush");
    }

    private void OnTestRuleClick(object sender, RoutedEventArgs e)
    {
        var profiles = _profileStore.LoadProfiles();
        var currentId = _profileStore.LoadCurrentProfileId();
        var profile = profiles.FirstOrDefault(item => item.Id == currentId) ?? profiles.FirstOrDefault();
        if (profile is null)
        {
            StatusText.Text = "没有可用方案";
            return;
        }

        var result = _ruleTestService.Test(profile, TargetBox.Text);
        _debugLogService.Add("规则测试", result.Target, result.Rule, result.Adapter, result.Status, result.Detail);
        StatusText.Text = $"{result.Target}：{result.Detail}";
        RefreshLogs();
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        _debugLogService.Clear();
    }

    private void OnDiagnosticsClick(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "正在生成网络诊断快照...";
        _previousSnapshot = _lastSnapshot;
        var label = CreateSnapshotLabel();
        var snapshot = _diagnosticsService.CreateSnapshot(label);
        _lastSnapshot = snapshot;
        _debugLogService.Add("诊断", "网络快照", "只读状态", "-", "完成", "已生成网络诊断快照");

        var window = InfoWindow.CreateDiagnosticsWindow(snapshot);
        window.Owner = this;
        window.ShowDialog();
        RefreshLogs();
    }

    private void OnCopySnapshotClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastSnapshot))
        {
            StatusText.Text = "请先生成一次诊断快照";
            return;
        }

        WpfClipboard.SetText(_lastSnapshot);
        StatusText.Text = "最近一次诊断快照已复制";
    }

    private void OnExportSnapshotClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastSnapshot))
        {
            StatusText.Text = "请先生成一次诊断快照";
            return;
        }

        var dialog = new Win32SaveFileDialog
        {
            Filter = "文本文件 (*.txt)|*.txt",
            FileName = $"DualNet-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            Title = "导出诊断快照"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, _lastSnapshot);
        StatusText.Text = "诊断快照已导出";
    }

    private void OnCompareSnapshotClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_previousSnapshot) || string.IsNullOrWhiteSpace(_lastSnapshot))
        {
            StatusText.Text = "请至少生成两次诊断快照后再对比";
            return;
        }

        var comparison = CreateSnapshotComparison(_previousSnapshot, _lastSnapshot);
        var window = InfoWindow.CreateDiagnosticsWindow(comparison);
        window.Owner = this;
        window.ShowDialog();
    }

    private static string CreateSnapshotLabel()
    {
        var activeSession = new ActiveSessionStore().Load();
        if (activeSession is null)
        {
            return "未启用或关闭后";
        }

        return activeSession.NetworkMode == DualNet.Models.NetworkMode.Dual ? "双网启用中" : "单网启用中";
    }

    private static string CreateSnapshotComparison(string previous, string current)
    {
        var previousLines = ExtractImportantLines(previous).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var currentLines = ExtractImportantLines(current).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removed = previousLines.Except(currentLines, StringComparer.OrdinalIgnoreCase).OrderBy(line => line).ToList();
        var added = currentLines.Except(previousLines, StringComparer.OrdinalIgnoreCase).OrderBy(line => line).ToList();

        var lines = new List<string>
        {
            "DualNet 诊断快照对比",
            $"生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}",
            "",
            "===== 新增或变化后的关键行 ====="
        };
        lines.AddRange(added.Count == 0 ? ["无明显新增关键行。"] : added.Select(line => "+ " + line));
        lines.Add("");
        lines.Add("===== 消失或变化前的关键行 =====");
        lines.AddRange(removed.Count == 0 ? ["无明显移除关键行。"] : removed.Select(line => "- " + line));
        lines.Add("");
        lines.Add("说明：对比重点提取默认路由、内网路由、接口 metric、IP/DNS/网关相关行，完整内容请分别导出快照查看。");
        return string.Join(Environment.NewLine, lines);
    }

    private static IEnumerable<string> ExtractImportantLines(string snapshot)
    {
        foreach (var line in snapshot.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.Contains("0.0.0.0", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("255.255", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Interface", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("接口", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Metric", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("跃点", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("IPv4", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Gateway", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("网关", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("DNS", StringComparison.OrdinalIgnoreCase))
            {
                yield return line;
            }
        }
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _debugLogService.Changed -= OnLogChanged;
        base.OnClosed(e);
    }
}

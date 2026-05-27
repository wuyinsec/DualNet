using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using MediaBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;
using MediaSolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace DualNet.Views;

public partial class OperationProgressWindow : Window, INotifyPropertyChanged
{
    private readonly Dictionary<string, OperationProgressStep> _stepMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly DispatcherTimer _autoCloseTimer;
    private OperationProgressStep? _currentStep;
    private string _statusTitle = "准备中";
    private string _statusDetail = "正在准备操作。";
    private string _logText = string.Empty;
    private bool _isRunning = true;
    private MediaBrush _statusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(92, 225, 190));
    private MediaBrush _statusSoftBrush = new MediaSolidColorBrush(MediaColor.FromRgb(187, 255, 210));

    public OperationProgressWindow(string title)
    {
        InitializeComponent();
        DataContext = this;
        StatusTitle = title;
        StatusDetail = "正在开始操作。";
        _autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        _autoCloseTimer.Tick += (_, _) =>
        {
            _autoCloseTimer.Stop();
            Close();
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<OperationProgressStep> Steps { get; } = [];

    public string StatusTitle
    {
        get => _statusTitle;
        private set => SetProperty(ref _statusTitle, value);
    }

    public string StatusDetail
    {
        get => _statusDetail;
        private set => SetProperty(ref _statusDetail, value);
    }

    public string LogText
    {
        get => _logText;
        private set => SetProperty(ref _logText, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public MediaBrush StatusBrush
    {
        get => _statusBrush;
        private set => SetProperty(ref _statusBrush, value);
    }

    public MediaBrush StatusSoftBrush
    {
        get => _statusSoftBrush;
        private set => SetProperty(ref _statusSoftBrush, value);
    }

    public void UpdateStage(string stage, string detail)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateStage(stage, detail));
            return;
        }

        _currentStep?.MarkSuccessIfRunning();
        var step = GetOrAddStep(stage);
        step.MarkRunning(detail);
        _currentStep = step;
        StatusTitle = stage;
        StatusDetail = detail;
        IsRunning = true;
        SetRunningBrush();
        AppendLog($"开始：{stage} - {detail}");
    }

    public void Complete(bool success, string detail)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => Complete(success, detail));
            return;
        }

        if (success)
        {
            _currentStep?.MarkSuccessIfRunning();
            StatusTitle = "操作成功";
            StatusDetail = detail;
            SetSuccessBrush();
            AppendLog($"完成：{detail}");
            IsRunning = false;
            _autoCloseTimer.Start();
            return;
        }

        _currentStep?.MarkFailed(detail);
        StatusTitle = "操作未完成";
        StatusDetail = detail;
        SetFailureBrush();
        AppendLog($"失败：{detail}");
        IsRunning = false;
    }

    private OperationProgressStep GetOrAddStep(string stage)
    {
        if (_stepMap.TryGetValue(stage, out var step))
        {
            return step;
        }

        step = new OperationProgressStep(stage);
        _stepMap[stage] = step;
        Steps.Add(step);
        return step;
    }

    private void AppendLog(string message)
    {
        LogText += $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
        LogTextBox.ScrollToEnd();
    }

    private void SetRunningBrush()
    {
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(92, 225, 190));
        StatusSoftBrush = new MediaSolidColorBrush(MediaColor.FromRgb(187, 255, 210));
    }

    private void SetSuccessBrush()
    {
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(30, 190, 78));
        StatusSoftBrush = new MediaSolidColorBrush(MediaColor.FromRgb(185, 250, 200));
    }

    private void SetFailureBrush()
    {
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(245, 72, 72));
        StatusSoftBrush = new MediaSolidColorBrush(MediaColor.FromRgb(255, 195, 195));
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class OperationProgressStep : INotifyPropertyChanged
{
    private string _detail = "等待执行";
    private string _glyph = "·";
    private MediaBrush _statusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(143, 154, 174));
    private bool _isRunning;

    public OperationProgressStep(string name)
    {
        Name = name;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; }

    public string Detail
    {
        get => _detail;
        private set => SetProperty(ref _detail, value);
    }

    public string Glyph
    {
        get => _glyph;
        private set => SetProperty(ref _glyph, value);
    }

    public MediaBrush StatusBrush
    {
        get => _statusBrush;
        private set => SetProperty(ref _statusBrush, value);
    }

    public void MarkRunning(string detail)
    {
        _isRunning = true;
        Detail = detail;
        Glyph = "…";
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(92, 225, 190));
    }

    public void MarkSuccessIfRunning()
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        Glyph = "✓";
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(62, 190, 85));
    }

    public void MarkFailed(string detail)
    {
        _isRunning = false;
        Detail = detail;
        Glyph = "×";
        StatusBrush = new MediaSolidColorBrush(MediaColor.FromRgb(245, 72, 72));
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

using System.Windows;
using System.Windows.Input;
using DualNet.Services;
using DualNet.ViewModels;

namespace DualNet.Views;

public partial class MainWindow : Window
{
    private readonly AppThemeService _themeService = new();
    private readonly DebugLogService _debugLogService = DebugLogService.Instance;
    private readonly ReleaseNoteService _releaseNoteService = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        SettingsButton.ContextMenu.PlacementTarget = SettingsButton;
        SettingsButton.ContextMenu.IsOpen = true;
    }

    private void OnOpenConfigMenuClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.OpenConfigCommand.Execute(null);
        }
    }

    private void OnOpenSystemSettingsMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(new SystemSettingsWindow());
    }

    private void OnDarkThemeMenuClick(object sender, RoutedEventArgs e)
    {
        ApplyTheme(AppTheme.Dark, "已切换为深色模式");
    }

    private void OnLightThemeMenuClick(object sender, RoutedEventArgs e)
    {
        ApplyTheme(AppTheme.Light, "已切换为浅色模式");
    }

    private void OnChangelogMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(InfoWindow.CreateReleaseNotesWindow(_releaseNoteService.GetReleaseNotes()));
    }

    private void OnUsageGuideMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(InfoWindow.CreateUsageGuideWindow());
    }

    private void OnAboutMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(InfoWindow.CreateAboutWindow());
    }

    private void OnDebugModeMenuClick(object sender, RoutedEventArgs e)
    {
        _debugLogService.SetEnabled(DebugModeMenuItem.IsChecked);
        DebugModeMenuItem.Header = DebugModeMenuItem.IsChecked ? "调试模式：已开启" : "调试模式：已关闭";
    }

    private void OnOpenDebugLogMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(new DebugLogWindow());
    }

    private void OnOpenConnectivityMonitorMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(new ConnectivityMonitorWindow());
    }

    private void OnOpenEnvironmentRecommendationMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(new EnvironmentRecommendationWindow());
    }

    private void OnOpenDnsStrategyMenuClick(object sender, RoutedEventArgs e)
    {
        ShowOwnedDialog(new DnsStrategyWindow());
    }

    private void ShowOwnedDialog(Window window)
    {
        window.Owner = this;
        window.ShowDialog();
    }

    private void ApplyTheme(AppTheme theme, string successMessage)
    {
        try
        {
            _themeService.Apply(theme);
            DarkThemeMenuItem.IsChecked = theme == AppTheme.Dark;
            LightThemeMenuItem.IsChecked = theme == AppTheme.Light;
            _debugLogService.Add("主题", "基础颜色", theme.ToString(), "-", "成功", successMessage);
        }
        catch (Exception exception)
        {
            _debugLogService.Add("主题", "基础颜色", theme.ToString(), "-", "失败", exception.Message);
        }
    }
}

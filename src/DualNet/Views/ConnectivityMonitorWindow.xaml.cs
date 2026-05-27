using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DualNet.Models;
using DualNet.Services;

namespace DualNet.Views;

public partial class ConnectivityMonitorWindow : Window
{
    private readonly ObservableCollection<ConnectivityMonitorResult> _results = [];
    private readonly SiteProfileStore _profileStore = new();
    private readonly ConnectivityMonitorService _monitorService = new();
    private bool _isRunning;

    public ConnectivityMonitorWindow()
    {
        InitializeComponent();
        ResultGrid.ItemsSource = _results;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await RunCheckAsync();
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private async void OnRunClick(object sender, RoutedEventArgs e)
    {
        await RunCheckAsync();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async Task RunCheckAsync()
    {
        if (_isRunning)
        {
            return;
        }

        _isRunning = true;
        RunButton.IsEnabled = false;
        StatusText.Text = "正在检测当前方案的目标和网关...";
        _results.Clear();

        try
        {
            var profile = LoadCurrentProfile();
            ProfileText.Text = $"{profile.ProfileName} / {(profile.NetworkMode == NetworkMode.Dual ? "双网模式" : "单网模式")}";
            var results = await Task.Run(() => _monitorService.CheckAsync(profile));
            foreach (var result in results)
            {
                _results.Add(result);
            }

            var failedCount = results.Count(result => !result.IsSuccess);
            StatusText.Text = failedCount == 0
                ? $"检测完成，共 {results.Count} 项，全部正常。"
                : $"检测完成，共 {results.Count} 项，异常 {failedCount} 项。";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"检测失败：{exception.Message}";
        }
        finally
        {
            RunButton.IsEnabled = true;
            _isRunning = false;
        }
    }

    private SiteProfile LoadCurrentProfile()
    {
        var profiles = _profileStore.LoadProfiles();
        var currentProfileId = _profileStore.LoadCurrentProfileId();
        return profiles.FirstOrDefault(profile => profile.Id == currentProfileId) ?? profiles.First();
    }
}

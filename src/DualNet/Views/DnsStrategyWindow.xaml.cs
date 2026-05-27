using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DualNet.Models;
using DualNet.Services;

namespace DualNet.Views;

public partial class DnsStrategyWindow : Window
{
    private readonly ObservableCollection<DnsStrategyInsight> _insights = [];
    private readonly SiteProfileStore _profileStore = new();
    private readonly DnsStrategyService _dnsStrategyService = new();

    public DnsStrategyWindow()
    {
        InitializeComponent();
        InsightGrid.ItemsSource = _insights;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await AnalyzeAsync();
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private async void OnAnalyzeClick(object sender, RoutedEventArgs e)
    {
        await AnalyzeAsync();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async Task AnalyzeAsync()
    {
        _insights.Clear();
        AnalyzeButton.IsEnabled = false;
        StatusText.Text = "正在分析当前方案的 DNS 风险...";
        try
        {
            var profile = LoadCurrentProfile();
            ProfileText.Text = $"{profile.ProfileName} / {(profile.NetworkMode == NetworkMode.Dual ? "双网模式" : "单网模式")}";
            var insights = await Task.Run(() => _dnsStrategyService.Analyze(profile));
            foreach (var insight in insights)
            {
                _insights.Add(insight);
            }

            StatusText.Text = "此窗口只做 DNS 风险解释，不会修改系统 DNS。";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"分析失败：{exception.Message}";
        }
        finally
        {
            AnalyzeButton.IsEnabled = true;
        }
    }

    private SiteProfile LoadCurrentProfile()
    {
        var profiles = _profileStore.LoadProfiles();
        var currentProfileId = _profileStore.LoadCurrentProfileId();
        return profiles.FirstOrDefault(profile => profile.Id == currentProfileId) ?? profiles.First();
    }
}

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DualNet.Models;
using DualNet.Services;

namespace DualNet.Views;

public partial class EnvironmentRecommendationWindow : Window
{
    private readonly ObservableCollection<EnvironmentRecommendation> _recommendations = [];
    private readonly SiteProfileStore _profileStore = new();
    private readonly EnvironmentRecommendationService _recommendationService = new();

    public EnvironmentRecommendationWindow()
    {
        InitializeComponent();
        RecommendationGrid.ItemsSource = _recommendations;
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
        _recommendations.Clear();
        AnalyzeButton.IsEnabled = false;
        StatusText.Text = "正在分析当前环境...";
        try
        {
            var profiles = _profileStore.LoadProfiles();
            var currentProfileId = _profileStore.LoadCurrentProfileId();
            var report = await Task.Run(() => _recommendationService.Analyze(profiles, currentProfileId));
            EnvironmentText.Text = report.EnvironmentSummary;
            foreach (var recommendation in report.Recommendations)
            {
                _recommendations.Add(recommendation);
            }

            StatusText.Text = "仅提示可能匹配的方案，不会自动切换或写入网络配置。";
        }
        catch (Exception exception)
        {
            EnvironmentText.Text = "读取当前环境失败。";
            StatusText.Text = exception.Message;
        }
        finally
        {
            AnalyzeButton.IsEnabled = true;
        }
    }
}

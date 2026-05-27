using System.Windows;
using System.Windows.Input;
using DualNet.Models;
using DualNet.Services;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace DualNet.Views;

public partial class SystemSettingsWindow : Window
{
    private readonly AppSettingsStore _settingsStore = new();
    private readonly StartupService _startupService = new();
    private readonly AppSettings _settings;

    public SystemSettingsWindow()
    {
        InitializeComponent();
        _settings = _settingsStore.Load();
        StartWithWindowsBox.IsChecked = _settings.StartWithWindows;
        RestoreSingleModeOnCloseBox.IsChecked = _settings.RestoreSingleModeOnClose;
        ScriptHooksEnabledBox.IsChecked = _settings.ScriptHooksEnabled;
        BeforeEnableScriptBox.Text = _settings.BeforeEnableScriptPath;
        AfterEnableScriptBox.Text = _settings.AfterEnableScriptPath;
        AfterCloseScriptBox.Text = _settings.AfterCloseScriptPath;
    }

    private void OnWindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var startWithWindows = StartWithWindowsBox.IsChecked == true;
        var startupResult = _startupService.Apply(startWithWindows);
        if (!startupResult.Success)
        {
            StatusText.Text = startupResult.Message;
            return;
        }

        _settings.StartWithWindows = startWithWindows;
        _settings.RestoreSingleModeOnClose = RestoreSingleModeOnCloseBox.IsChecked == true;
        _settings.ScriptHooksEnabled = ScriptHooksEnabledBox.IsChecked == true;
        _settings.BeforeEnableScriptPath = BeforeEnableScriptBox.Text.Trim();
        _settings.AfterEnableScriptPath = AfterEnableScriptBox.Text.Trim();
        _settings.AfterCloseScriptPath = AfterCloseScriptBox.Text.Trim();
        if (!ValidateScriptHookSettings(_settings))
        {
            return;
        }

        _settingsStore.Save(_settings);
        StatusText.Text = "系统配置已保存";
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnBrowseBeforeEnableScriptClick(object sender, RoutedEventArgs e) => BrowseScript(BeforeEnableScriptBox);

    private void OnBrowseAfterEnableScriptClick(object sender, RoutedEventArgs e) => BrowseScript(AfterEnableScriptBox);

    private void OnBrowseAfterCloseScriptClick(object sender, RoutedEventArgs e) => BrowseScript(AfterCloseScriptBox);

    private void BrowseScript(WpfTextBox targetBox)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择脚本或程序",
            Filter = "脚本或程序|*.ps1;*.cmd;*.bat;*.exe|所有文件|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == true)
        {
            targetBox.Text = dialog.FileName;
        }
    }

    private bool ValidateScriptHookSettings(AppSettings settings)
    {
        if (!settings.ScriptHooksEnabled)
        {
            return true;
        }

        return ValidateScriptPath("启用前脚本", settings.BeforeEnableScriptPath)
            && ValidateScriptPath("启用后脚本", settings.AfterEnableScriptPath)
            && ValidateScriptPath("关闭后脚本", settings.AfterCloseScriptPath);
    }

    private bool ValidateScriptPath(string label, string path)
    {
        if (ScriptHookService.ValidateConfiguredScriptPath(label, path, out var message))
        {
            return true;
        }

        StatusText.Text = message;
        return false;
    }
}

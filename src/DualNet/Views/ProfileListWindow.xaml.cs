using System.Windows;
using System.Windows.Input;
using System.Text.Json;
using System.IO;
using DualNet.Models;
using DualNet.Services;
using DualNet.ViewModels;
using Win32OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using Win32SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using WpfMessageBox = System.Windows.MessageBox;

namespace DualNet.Views;

public partial class ProfileListWindow : Window
{
    private readonly SiteProfileStore _profileStore = new();
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    private List<SiteProfile> _profiles = [];
    private readonly HashSet<string> _selectedProfileIds = new(StringComparer.OrdinalIgnoreCase);
    private string? _currentProfileId;

    public ProfileListWindow()
    {
        InitializeComponent();
        LoadProfiles();
    }

    public bool HasChanges { get; private set; }

    private void LoadProfiles()
    {
        _profiles = _profileStore.LoadProfiles().ToList();
        _selectedProfileIds.RemoveWhere(id => _profiles.All(profile => profile.Id != id));
        _currentProfileId = _profileStore.LoadCurrentProfileId();
        if (string.IsNullOrWhiteSpace(_currentProfileId) || _profiles.All(profile => profile.Id != _currentProfileId))
        {
            _currentProfileId = _profiles.FirstOrDefault()?.Id;
            if (!string.IsNullOrWhiteSpace(_currentProfileId))
            {
                _profileStore.SaveCurrentProfileId(_currentProfileId);
            }
        }

        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        var filteredProfiles = string.IsNullOrWhiteSpace(query)
            ? _profiles
            : _profiles.Where(profile => MatchesSearch(profile, query)).ToList();

        ProfileItems.ItemsSource = filteredProfiles
            .OrderByDescending(profile => profile.Id == _currentProfileId)
            .ThenBy(profile => string.IsNullOrWhiteSpace(profile.CustomerName) ? "未分组" : profile.CustomerName)
            .ThenByDescending(profile => profile.LastUsedAt ?? DateTimeOffset.MinValue)
            .ThenBy(profile => profile.ProfileName)
            .Select(CreateViewModel)
            .ToList();
        SetListStatus(query, filteredProfiles.Count);
    }

    private SiteProfileViewModel CreateViewModel(SiteProfile profile)
    {
        var intranet = string.IsNullOrWhiteSpace(profile.IntranetAdapter.AdapterName) ? "内网未选" : profile.IntranetAdapter.AdapterName;
        var internet = string.IsNullOrWhiteSpace(profile.InternetAdapter.AdapterName) ? "外网未选" : profile.InternetAdapter.AdapterName;
        return new SiteProfileViewModel
        {
            Id = profile.Id,
            ProfileName = string.IsNullOrWhiteSpace(profile.ProfileName) ? "未命名方案" : profile.ProfileName,
            CustomerName = string.IsNullOrWhiteSpace(profile.CustomerName) ? "未绑定单位" : profile.CustomerName,
            ModeText = profile.NetworkMode == NetworkMode.Single ? "单网模式" : "双网模式",
            AdapterSummary = profile.NetworkMode == NetworkMode.Single ? intranet : $"{intranet} / {internet}",
            RouteSummary = RouteTargetHelper.CreateSummary(profile),
            GroupName = string.IsNullOrWhiteSpace(profile.CustomerName) ? "未分组" : profile.CustomerName,
            LastUsedText = profile.LastUsedAt?.ToLocalTime().ToString("MM-dd HH:mm") ?? "尚未使用",
            Notes = profile.Notes,
            IsCurrent = profile.Id == _currentProfileId,
            IsLocked = profile.IsLocked,
            LockText = profile.IsLocked ? "只读" : string.Empty,
            IsSelected = _selectedProfileIds.Contains(profile.Id)
        };
    }

    private void SetListStatus(string query, int filteredCount)
    {
        var selected = _selectedProfileIds.Count;
        var prefix = string.IsNullOrWhiteSpace(query)
            ? $"共 {_profiles.Count} 个方案"
            : $"匹配 {filteredCount} / {_profiles.Count} 个方案";
        StatusText.Text = selected > 0 ? $"{prefix}，已选 {selected} 个" : prefix;
    }

    private static bool MatchesSearch(SiteProfile profile, string query)
    {
        var haystack = string.Join(' ', [
            profile.ProfileName,
            profile.CustomerName,
            profile.IntranetAdapter.AdapterName,
            profile.InternetAdapter.AdapterName,
            RouteTargetHelper.CreateSummary(profile),
            profile.Notes
        ]);
        return haystack.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void OnUseClick(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is not { } profileId)
        {
            return;
        }

        _profileStore.SaveCurrentProfileId(profileId);
        HasChanges = true;
        LoadProfiles();
        StatusText.Text = "已切换当前方案";
    }

    private void OnEditClick(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is { } profileId)
        {
            OpenEditor(profileId);
        }
    }

    private void OnNewClick(object sender, RoutedEventArgs e)
    {
        OpenEditor(null);
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is not { } profileId)
        {
            return;
        }

        var source = _profiles.FirstOrDefault(item => item.Id == profileId);
        if (source is null)
        {
            return;
        }

        var copy = CloneProfile(source);
        copy.Id = Guid.NewGuid().ToString("N");
        copy.ProfileName = $"{source.ProfileName} 副本";
        copy.IsLocked = false;
        copy.LastUsedAt = null;
        _profiles.Add(copy);
        _profileStore.SaveProfiles(_profiles);
        HasChanges = true;
        LoadProfiles();
        StatusText.Text = "方案已复制";
    }

    private void OpenEditor(string? profileId)
    {
        var window = new ConfigWindow(profileId)
        {
            Owner = this
        };
        if (window.ShowDialog() == true)
        {
            HasChanges = true;
            LoadProfiles();
        }
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is not { } profileId)
        {
            return;
        }

        var profile = _profiles.FirstOrDefault(item => item.Id == profileId);
        if (profile is null)
        {
            return;
        }

        if (profile.IsLocked)
        {
            StatusText.Text = "该方案已锁定，不能删除；如需删除请先编辑并取消锁定";
            return;
        }

        var result = WpfMessageBox.Show($"确认删除方案“{profile.ProfileName}”吗？", "删除方案", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        _profiles.Remove(profile);
        _selectedProfileIds.Remove(profileId);
        if (_profiles.Count == 0)
        {
            _profiles.Add(new SiteProfile
            {
                ProfileName = "默认现场方案",
                CustomerName = "未绑定单位",
                Notes = "删除最后一个方案后自动创建"
            });
        }

        _profileStore.SaveProfiles(_profiles);
        if (_currentProfileId == profileId || _profiles.All(item => item.Id != _currentProfileId))
        {
            _profileStore.SaveCurrentProfileId(_profiles[0].Id);
        }

        HasChanges = true;
        LoadProfiles();
        StatusText.Text = "方案已删除";
    }

    private void OnSearchChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        LoadProfiles();
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Win32OpenFileDialog
        {
            Filter = "DualNet 方案文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            Title = "导入 DualNet 方案"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(dialog.FileName);
            var imported = JsonSerializer.Deserialize<List<SiteProfile>>(json, SerializerOptions);
            if (imported is not { Count: > 0 })
            {
                StatusText.Text = "未找到可导入方案";
                return;
            }

            foreach (var profile in imported)
            {
                if (string.IsNullOrWhiteSpace(profile.Id) || _profiles.Any(item => item.Id == profile.Id))
                {
                    profile.Id = Guid.NewGuid().ToString("N");
                }

                if (string.IsNullOrWhiteSpace(profile.ProfileName))
                {
                    profile.ProfileName = "导入方案";
                }
            }

            _profiles.AddRange(imported);
            _profileStore.SaveProfiles(_profiles);
            HasChanges = true;
            LoadProfiles();
            StatusText.Text = $"已导入 {imported.Count} 个方案";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"导入失败：{exception.Message}";
        }
    }

    private void OnProfileSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is not { } profileId)
        {
            return;
        }

        if (sender is System.Windows.Controls.CheckBox { IsChecked: true })
        {
            _selectedProfileIds.Add(profileId);
        }
        else
        {
            _selectedProfileIds.Remove(profileId);
        }

        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        var filteredCount = string.IsNullOrWhiteSpace(query)
            ? _profiles.Count
            : _profiles.Count(profile => MatchesSearch(profile, query));
        SetListStatus(query, filteredCount);
    }

    private void OnExportOneClick(object sender, RoutedEventArgs e)
    {
        if (GetProfileId(sender) is not { } profileId)
        {
            return;
        }

        var profile = _profiles.FirstOrDefault(item => item.Id == profileId);
        if (profile is null)
        {
            return;
        }

        ExportProfiles([profile], $"DualNet-profile-{SanitizeFileName(profile.ProfileName)}-{DateTime.Now:yyyyMMdd-HHmm}.json", "方案已导出");
    }

    private void OnExportSelectedClick(object sender, RoutedEventArgs e)
    {
        var selectedProfiles = _profiles.Where(profile => _selectedProfileIds.Contains(profile.Id)).ToList();
        if (selectedProfiles.Count == 0)
        {
            StatusText.Text = "请先勾选要导出的方案";
            return;
        }

        ExportProfiles(selectedProfiles, $"DualNet-profiles-selected-{DateTime.Now:yyyyMMdd-HHmm}.json", $"已导出 {selectedProfiles.Count} 个选中方案");
    }

    private void OnExportAllClick(object sender, RoutedEventArgs e)
    {
        ExportProfiles(_profiles, $"DualNet-profiles-all-{DateTime.Now:yyyyMMdd-HHmm}.json", $"已导出全部 {_profiles.Count} 个方案");
    }

    private void ExportProfiles(IEnumerable<SiteProfile> profilesToExport, string fileName, string successMessage)
    {
        var profiles = profilesToExport.ToList();
        if (profiles.Count == 0)
        {
            StatusText.Text = "没有可导出的方案";
            return;
        }

        var dialog = new Win32SaveFileDialog
        {
            Filter = "DualNet 方案文件 (*.json)|*.json",
            FileName = fileName,
            Title = "导出 DualNet 方案"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(profiles, SerializerOptions);
            File.WriteAllText(dialog.FileName, json);
            StatusText.Text = successMessage;
        }
        catch (Exception exception)
        {
            StatusText.Text = $"导出失败：{exception.Message}";
        }
    }

    private void OnBackupClick(object sender, RoutedEventArgs e)
    {
        try
        {
            _profileStore.SaveProfiles(_profiles);
            var backupPath = Path.Combine(
                Path.GetDirectoryName(_profileStore.ProfileFilePath) ?? Environment.CurrentDirectory,
                $"site-profiles.backup-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            File.Copy(_profileStore.ProfileFilePath, backupPath, overwrite: true);
            StatusText.Text = $"已备份：{Path.GetFileName(backupPath)}";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"备份失败：{exception.Message}";
        }
    }

    private static SiteProfile CloneProfile(SiteProfile profile)
    {
        var json = JsonSerializer.Serialize(profile, SerializerOptions);
        return JsonSerializer.Deserialize<SiteProfile>(json, SerializerOptions) ?? new SiteProfile();
    }

    private static string SanitizeFileName(string value)
    {
        var name = string.IsNullOrWhiteSpace(value) ? "profile" : value.Trim();
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalidChar, '-');
        }

        return name.Length > 40 ? name[..40] : name;
    }

    private static string? GetProfileId(object sender)
    {
        return sender is FrameworkElement { Tag: string profileId } ? profileId : null;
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
        DialogResult = HasChanges;
    }
}

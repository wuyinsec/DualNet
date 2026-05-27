using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using DualNet.Models;
using DualNet.Services;
using DualNet.Views;

namespace DualNet.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly NetworkAdapterService _networkAdapterService;
    private readonly SiteProfileStore _siteProfileStore;
    private readonly AdminPrivilegeService _adminPrivilegeService;
    private readonly NetworkConfigurationService _networkConfigurationService;
    private readonly ConnectionCheckService _connectionCheckService;
    private readonly RouteService _routeService;
    private readonly ProfileValidationService _profileValidationService;
    private readonly DebugLogService _debugLogService;
    private readonly ActiveSessionStore _activeSessionStore;
    private readonly AppSettingsStore _appSettingsStore;
    private readonly ScriptHookService _scriptHookService;
    private readonly List<SiteProfile> _siteProfiles = [];
    private readonly DispatcherTimer _routeDriftTimer;

    private string? _currentProfileId;
    private bool _isDualModeEnabled;
    private bool _isAdministrator;
    private string _connectionStatus = "待启用";
    private string _statusDetail = "选择配置后点击启用";
    private string _permissionStatus = "权限检测中";
    private string _profileStatus = "未加载配置";
    private string _currentProfileName = "默认现场方案";
    private string _currentModeText = "双网模式";
    private string _adapterSummary = "内网未配置 / 外网未配置";
    private string _defaultRouteSummary = "默认出口未检查";
    private string _intranetRouteSummary = "内网路由未配置";
    private string _checkTargetSummary = "检测目标未配置";
    private string _driftGuardStatus = "路由守护未启用";
    private string _checkStatus = "尚未检测";
    private string _primaryActionSubtext = "应用当前方案";
    private string _operationStageTitle = "准备中";
    private string _operationStageDetail = "正在准备操作。";
    private bool _isOperationBusy;
    private bool _isRepairingRouteDrift;
    private RouteRule? _appliedRouteRule;
    private OperationProgressWindow? _operationProgressWindow;

    public MainViewModel()
        : this(
            new NetworkAdapterService(),
            new SiteProfileStore(),
            new AdminPrivilegeService(),
            new NetworkConfigurationService(),
            new ConnectionCheckService(),
            new RouteService(),
            new ProfileValidationService(),
            DebugLogService.Instance,
            new ActiveSessionStore(),
            new AppSettingsStore())
    {
    }

    public MainViewModel(
        NetworkAdapterService networkAdapterService,
        SiteProfileStore siteProfileStore,
        AdminPrivilegeService adminPrivilegeService,
        NetworkConfigurationService networkConfigurationService,
        ConnectionCheckService connectionCheckService,
        RouteService routeService,
        ProfileValidationService profileValidationService,
        DebugLogService debugLogService,
        ActiveSessionStore activeSessionStore,
        AppSettingsStore appSettingsStore,
        ScriptHookService? scriptHookService = null)
    {
        _networkAdapterService = networkAdapterService;
        _siteProfileStore = siteProfileStore;
        _adminPrivilegeService = adminPrivilegeService;
        _networkConfigurationService = networkConfigurationService;
        _connectionCheckService = connectionCheckService;
        _routeService = routeService;
        _profileValidationService = profileValidationService;
        _debugLogService = debugLogService;
        _activeSessionStore = activeSessionStore;
        _appSettingsStore = appSettingsStore;
        _scriptHookService = scriptHookService ?? new ScriptHookService(appSettingsStore, debugLogService);
        _routeDriftTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _routeDriftTimer.Tick += OnRouteDriftTimerTick;

        ToggleDualModeCommand = new RelayCommand(() => _ = ToggleDualModeAsync(), () => !IsOperationBusy);
        OpenConfigCommand = new RelayCommand(OpenConfig);
        RestartAsAdminCommand = new RelayCommand(RestartAsAdministrator);

        RefreshPermission();
        LoadProfiles();
        RestoreActiveSessionState();
    }

    public ObservableCollection<SiteProfileViewModel> Profiles { get; } = [];

    public RelayCommand ToggleDualModeCommand { get; }
    public ICommand OpenConfigCommand { get; }
    public ICommand RestartAsAdminCommand { get; }

    public bool IsAdministrator
    {
        get => _isAdministrator;
        private set => SetProperty(ref _isAdministrator, value);
    }

    public bool IsDualModeEnabled
    {
        get => _isDualModeEnabled;
        private set
        {
            if (SetProperty(ref _isDualModeEnabled, value))
            {
                ConnectionStatus = value ? "已连接" : "待启用";
            }
        }
    }

    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    public string StatusDetail
    {
        get => _statusDetail;
        private set => SetProperty(ref _statusDetail, value);
    }

    public string PermissionStatus
    {
        get => _permissionStatus;
        private set => SetProperty(ref _permissionStatus, value);
    }

    public string ProfileStatus
    {
        get => _profileStatus;
        private set => SetProperty(ref _profileStatus, value);
    }

    public string CurrentProfileName
    {
        get => _currentProfileName;
        private set => SetProperty(ref _currentProfileName, value);
    }

    public string CurrentModeText
    {
        get => _currentModeText;
        private set => SetProperty(ref _currentModeText, value);
    }

    public string AdapterSummary
    {
        get => _adapterSummary;
        private set => SetProperty(ref _adapterSummary, value);
    }

    public string DefaultRouteSummary
    {
        get => _defaultRouteSummary;
        private set => SetProperty(ref _defaultRouteSummary, value);
    }

    public string IntranetRouteSummary
    {
        get => _intranetRouteSummary;
        private set => SetProperty(ref _intranetRouteSummary, value);
    }

    public string CheckTargetSummary
    {
        get => _checkTargetSummary;
        private set => SetProperty(ref _checkTargetSummary, value);
    }

    public string DriftGuardStatus
    {
        get => _driftGuardStatus;
        private set => SetProperty(ref _driftGuardStatus, value);
    }

    public string CheckStatus
    {
        get => _checkStatus;
        private set => SetProperty(ref _checkStatus, value);
    }

    public bool IsOperationBusy
    {
        get => _isOperationBusy;
        private set
        {
            if (SetProperty(ref _isOperationBusy, value))
            {
                ToggleDualModeCommand.RaiseCanExecuteChanged();
                OnPrimaryActionChanged();
            }
        }
    }

    public string PrimaryActionSubtext
    {
        get => _primaryActionSubtext;
        private set => SetProperty(ref _primaryActionSubtext, value);
    }

    public string OperationStageTitle
    {
        get => _operationStageTitle;
        private set => SetProperty(ref _operationStageTitle, value);
    }

    public string OperationStageDetail
    {
        get => _operationStageDetail;
        private set => SetProperty(ref _operationStageDetail, value);
    }

    public string PrimaryActionText => IsOperationBusy ? "正在处理" : IsDualModeEnabled ? "点我关闭" : "点我启动";
    public Visibility RestartAdminVisibility => IsAdministrator ? Visibility.Collapsed : Visibility.Visible;
    public bool CanSwitchProfileFromTray => !IsOperationBusy && !IsDualModeEnabled;
    public string TrayStatusText => IsOperationBusy
        ? $"DualNet：{ConnectionStatus} · {OperationStageTitle}"
        : $"DualNet：{ConnectionStatus} · {CurrentProfileName}";

    public void RequestToggleDualMode()
    {
        if (ToggleDualModeCommand.CanExecute(null))
        {
            ToggleDualModeCommand.Execute(null);
        }
    }

    public IReadOnlyList<TrayProfileMenuItem> GetTrayRecentProfiles(int maxCount = 5)
    {
        return _siteProfiles
            .OrderByDescending(profile => profile.Id == _currentProfileId)
            .ThenByDescending(profile => profile.LastUsedAt ?? DateTimeOffset.MinValue)
            .ThenBy(profile => profile.ProfileName)
            .Take(maxCount)
            .Select(profile => new TrayProfileMenuItem(
                profile.Id,
                string.IsNullOrWhiteSpace(profile.ProfileName) ? "未命名方案" : profile.ProfileName,
                profile.Id == _currentProfileId))
            .ToList();
    }

    public bool SwitchCurrentProfileFromTray(string profileId)
    {
        if (IsOperationBusy)
        {
            StatusDetail = "当前正在处理网络配置，暂不能切换方案";
            return false;
        }

        if (IsDualModeEnabled)
        {
            StatusDetail = "当前已启用，请先关闭 DualNet 后再切换方案";
            return false;
        }

        var profile = _siteProfiles.FirstOrDefault(item => item.Id == profileId);
        if (profile is null)
        {
            StatusDetail = "未找到要切换的方案";
            return false;
        }

        _siteProfileStore.SaveCurrentProfileId(profile.Id);
        LoadProfiles();
        StatusDetail = $"已切换到方案：{profile.ProfileName}";
        return true;
    }

    private async Task ToggleDualModeAsync()
    {
        if (IsOperationBusy)
        {
            return;
        }

        var closing = IsDualModeEnabled;
        var operationSucceeded = false;
        IsOperationBusy = true;
        PrimaryActionSubtext = "请稍候，不要关闭";
        ConnectionStatus = closing ? "关闭中" : "启用中";
        BeginOperationProgress(closing ? "关闭 DualNet" : "启用 DualNet");
        await Task.Yield();

        try
        {
            if (closing)
            {
                operationSucceeded = await DisableDualModeAsync();
            }
            else
            {
                operationSucceeded = await EnableDualModeAsync();
            }
        }
        catch (Exception exception)
        {
            CheckStatus = "操作异常";
            StatusDetail = $"操作失败：{exception.Message}";
            _debugLogService.Add("异常", "启停流程", CurrentModeText, AdapterSummary, "失败", exception.Message);
            operationSucceeded = false;
        }
        finally
        {
            CompleteOperationProgress(operationSucceeded, StatusDetail);
            IsOperationBusy = false;
            PrimaryActionSubtext = IsDualModeEnabled ? "恢复启用前状态" : "应用当前方案";
        }
    }

    private void OnPrimaryActionChanged()
    {
        OnPropertyChanged(nameof(PrimaryActionText));
    }

    private void RestoreActiveSessionState()
    {
        var session = _activeSessionStore.Load();
        if (session is null)
        {
            return;
        }

        _appliedRouteRule = session.AppliedRouteRule;
        IsDualModeEnabled = true;
        PrimaryActionSubtext = "恢复启用前状态";
        CheckStatus = "检测到上次启用状态";
        StatusDetail = session.RestoreAdaptersOnClose
            ? "检测到上次已应用配置，点击关闭可尝试回滚路由并恢复网卡配置"
            : "检测到单网配置已应用，点击关闭只清除 DualNet 状态并保留当前网卡配置";
        _debugLogService.Add("会话", "恢复状态", GetModeText(session.NetworkMode), "-", "信息", "已读取上次启用会话");
        if (session.NetworkMode == NetworkMode.Dual)
        {
            StartRouteDriftGuard();
        }
    }

    private void LoadProfiles()
    {
        _siteProfiles.Clear();
        _siteProfiles.AddRange(_siteProfileStore.LoadProfiles());
        EnsureCurrentProfile();
        EnsureProfileDefaults();
        RefreshProfileViewModels();
        RefreshCurrentProfileSummary();
        ProfileStatus = $"已加载 {Profiles.Count} 个现场方案";
    }

    private void RefreshProfileViewModels()
    {
        Profiles.Clear();
        foreach (var profile in _siteProfiles
            .OrderByDescending(profile => profile.Id == _currentProfileId)
            .ThenByDescending(profile => profile.LastUsedAt ?? DateTimeOffset.MinValue)
            .ThenBy(profile => profile.ProfileName))
        {
            Profiles.Add(new SiteProfileViewModel
            {
                ProfileName = profile.ProfileName,
                CustomerName = profile.CustomerName,
                Id = profile.Id,
                IntranetCidr = profile.IntranetCidr,
                RouteSummary = RouteTargetHelper.CreateSummary(profile),
                GroupName = string.IsNullOrWhiteSpace(profile.CustomerName) ? "未分组" : profile.CustomerName,
                IsLocked = profile.IsLocked,
                LockText = profile.IsLocked ? "只读" : string.Empty,
                Notes = profile.Notes,
                LastUsedText = profile.LastUsedAt?.ToLocalTime().ToString("MM-dd HH:mm") ?? "尚未使用",
                ModeText = GetModeText(profile.NetworkMode),
                AdapterSummary = GetProfileAdapterSummary(profile),
                IsCurrent = profile.Id == _currentProfileId
            });
        }
    }

    private void EnsureCurrentProfile()
    {
        _currentProfileId = _siteProfileStore.LoadCurrentProfileId();
        if (string.IsNullOrWhiteSpace(_currentProfileId) || _siteProfiles.All(profile => profile.Id != _currentProfileId))
        {
            _currentProfileId = _siteProfiles.FirstOrDefault()?.Id;
            if (!string.IsNullOrWhiteSpace(_currentProfileId))
            {
                _siteProfileStore.SaveCurrentProfileId(_currentProfileId);
            }
        }
    }

    private void RefreshPermission()
    {
        IsAdministrator = _adminPrivilegeService.IsAdministrator();
        PermissionStatus = IsAdministrator ? "管理员权限已就绪" : "需要管理员权限才能应用配置";
        OnPropertyChanged(nameof(RestartAdminVisibility));
    }

    private void RestartAsAdministrator()
    {
        StatusDetail = "正在请求管理员权限，请留意系统 UAC 弹窗。";
        var result = _adminPrivilegeService.TryRestartAsAdministrator();
        StatusDetail = result.Message;
        _debugLogService.Add("权限", "管理员重启", "-", "-", result.Started ? "已发起" : "失败", result.Message);
        if (result.Started)
        {
            System.Windows.Application.Current.Shutdown();
        }
    }

    private async Task<bool> EnableDualModeAsync()
    {
        SetOperationStage("检查管理员权限", "正在确认 DualNet 是否具备写入网卡和路由的权限。");
        await Task.Yield();
        RefreshPermission();
        _debugLogService.Add("启用", "管理员权限", "-", "-", IsAdministrator ? "通过" : "失败", PermissionStatus);
        if (!IsAdministrator)
        {
            StatusDetail = "请先以管理员身份运行后再启用";
            return false;
        }

        SetOperationStage("校验当前方案", "正在检查方案、网卡和必填配置。");
        await Task.Yield();
        var profile = GetCurrentProfile();
        if (profile is null)
        {
            StatusDetail = "未找到现场方案";
            _debugLogService.Add("启用", "当前方案", "-", "-", "失败", StatusDetail);
            return false;
        }

        _debugLogService.Add("启用", profile.ProfileName, GetModeText(profile.NetworkMode), GetProfileAdapterSummary(profile), "开始", "开始启用当前方案");
        var validationResult = _profileValidationService.ValidateForEnable(profile);
        _debugLogService.Add("方案校验", profile.ProfileName, GetModeText(profile.NetworkMode), GetProfileAdapterSummary(profile), validationResult.Success ? "通过" : "失败", validationResult.Message);
        if (!validationResult.Success)
        {
            StatusDetail = validationResult.Message;
            return false;
        }

        SetOperationStage("记录启用快照", "正在保存启用前网卡和路由状态。");
        await Task.Yield();
        var session = CreateActiveSession(profile);
        if (session is null)
        {
            StatusDetail = "无法读取当前网卡原始配置，已取消启用";
            _debugLogService.Add("会话", profile.ProfileName, "原始配置", GetProfileAdapterSummary(profile), "失败", StatusDetail);
            return false;
        }

        _activeSessionStore.Save(session);
        if (!await RunRequiredScriptHookAsync(ScriptHookStage.BeforeEnable))
        {
            _activeSessionStore.Clear();
            return false;
        }

        SetOperationStage("应用网卡配置", "正在写入 DHCP 或静态 IP/DNS 配置。");
        await Task.Yield();
        var configResult = await Task.Run(() => ApplyAdapterConfigurations(profile));
        _debugLogService.Add("网卡配置", profile.ProfileName, profile.NetworkMode == NetworkMode.Single ? "单网配置" : "双网配置", GetProfileAdapterSummary(profile), configResult.Success ? "成功" : "失败", configResult.Message);
        if (!configResult.Success)
        {
            StatusDetail = configResult.Message;
            await RollbackFailedEnableAsync(session, [], configResult.Message);
            return false;
        }

        SetOperationStage("应用路由规则", profile.NetworkMode == NetworkMode.Single ? "单网模式无需写入分流路由。" : "正在写入内网目标静态路由。");
        await Task.Yield();
        var routeResult = await Task.Run(() => ApplyRouteIfNeeded(profile));
        _debugLogService.Add("路由", RouteTargetHelper.CreateSummary(profile), profile.NetworkMode == NetworkMode.Single ? "单网模式" : "内网规则", profile.IntranetAdapter.AdapterName, routeResult.Success ? "成功" : "失败", routeResult.Message);
        StatusDetail = routeResult.Success ? "配置已应用，正在检测连接" : routeResult.Message;
        if (!routeResult.Success)
        {
            await RollbackFailedEnableAsync(session, routeResult.Rules, routeResult.Message);
            return false;
        }

        SetOperationStage("优化路由优先级", profile.NetworkMode == NetworkMode.Single ? "单网模式无需调整双网路由优先级。" : "正在确保公网默认路由优先走外网网卡。");
        await Task.Yield();
        var metricResult = await Task.Run(() => ApplyInterfaceMetricsIfNeeded(profile));
        _debugLogService.Add("路由优先级", profile.ProfileName, GetModeText(profile.NetworkMode), GetProfileAdapterSummary(profile), metricResult.Success ? "成功" : "失败", metricResult.Message);
        if (!metricResult.Success)
        {
            StatusDetail = metricResult.Message;
            await RollbackFailedEnableAsync(session, routeResult.Rules, metricResult.Message);
            return false;
        }

        _appliedRouteRule = routeResult.Rule;
        session.AppliedRouteRule = routeResult.Rule;
        session.AppliedRouteRules = routeResult.Rules;
        _activeSessionStore.Save(session);
        profile.LastUsedAt = DateTimeOffset.Now;
        _siteProfileStore.SaveProfiles(_siteProfiles);
        RefreshProfileViewModels();
        IsDualModeEnabled = true;
        if (profile.NetworkMode == NetworkMode.Dual)
        {
            StartRouteDriftGuard();
        }
        OnPrimaryActionChanged();
        var checkSuccess = await RunConnectionCheckAsync(profile);
        await RunOptionalScriptHookAsync(ScriptHookStage.AfterEnable);
        return checkSuccess;
    }

    public async Task<bool> DisableDualModeAsync()
    {
        SetOperationStage("关闭 DualNet", "正在回滚本次启用状态。");
        await Task.Yield();
        var session = _activeSessionStore.Load();
        var routeRule = _appliedRouteRule ?? session?.AppliedRouteRule;
        var routeRules = session?.AppliedRouteRules is { Count: > 0 }
            ? session.AppliedRouteRules
            : routeRule is null ? [] : new List<RouteRule> { routeRule };
        var routeSuccess = true;
        StopRouteDriftGuard();

        if (routeRules.Count > 0)
        {
            SetOperationStage("删除本次路由", "正在删除或确认本次内网路由已清理。");
            await Task.Yield();
            var result = await Task.Run(() => _routeService.RemoveRoutes(routeRules));
            routeSuccess = result.Success;
            _debugLogService.Add("路由回滚", $"{routeRules.Count} 条规则", "删除内网规则", "-", result.Success ? "成功" : "失败", result.Message);
            StatusDetail = result.Success ? "本次内网路由已移除" : result.Message;
        }

        if (session is { RestoreAdaptersOnClose: true })
        {
            SetOperationStage("恢复网卡配置", "正在恢复启用前的网卡配置；缺失网卡会自动跳过。");
            await Task.Yield();
        }

        var restoreSuccess = session is null || !session.RestoreAdaptersOnClose || await RestoreAdapterConfigurationsAsync(session);
        if (routeSuccess && restoreSuccess)
        {
            SetOperationStage("清理启用会话", "正在清理本次启用状态。");
            await Task.Yield();
            _activeSessionStore.Clear();
            _appliedRouteRule = null;
            IsDualModeEnabled = false;
            CheckStatus = "尚未检测";
            DriftGuardStatus = "路由守护未启用";
            PrimaryActionSubtext = "应用当前方案";
            StatusDetail = session is { RestoreAdaptersOnClose: false }
                ? "DualNet 已关闭，单网模式已保留当前网卡配置"
                : "DualNet 已关闭，已清理本次会话并尽量恢复启用前配置";
            OnPrimaryActionChanged();
            await RunOptionalScriptHookAsync(ScriptHookStage.AfterClose);
            return true;
        }

        StatusDetail = "关闭未完全成功，请查看调试日志或手动检查网卡/路由配置";
        return false;
    }

    public async Task<bool> PrepareForApplicationExitAsync()
    {
        if (IsOperationBusy)
        {
            StatusDetail = "当前正在处理网络配置，请等待完成后再退出";
            return false;
        }

        if (!IsDualModeEnabled)
        {
            return true;
        }

        IsOperationBusy = true;
        PrimaryActionSubtext = "请稍候，不要关闭";
        ConnectionStatus = "关闭中";
        BeginOperationProgress("关闭 DualNet");
        await Task.Yield();

        try
        {
            var success = await DisableDualModeAsync();
            CompleteOperationProgress(success, StatusDetail);
            return success;
        }
        catch (Exception exception)
        {
            StatusDetail = $"关闭失败：{exception.Message}";
            _debugLogService.Add("异常", "退出关闭流程", CurrentModeText, AdapterSummary, "失败", exception.Message);
            CompleteOperationProgress(false, StatusDetail);
            return false;
        }
        finally
        {
            IsOperationBusy = false;
            PrimaryActionSubtext = IsDualModeEnabled ? "恢复启用前状态" : "应用当前方案";
        }
    }

    private void OpenConfig()
    {
        var window = new ProfileListWindow
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        var result = window.ShowDialog();
        if (result == true || window.HasChanges)
        {
            LoadProfiles();
            StatusDetail = "方案已更新";
        }
    }

    private void EnsureProfileDefaults()
    {
        var adapters = _networkAdapterService.GetAdapters();
        var profile = GetCurrentProfile();
        if (profile is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(profile.IntranetAdapter.AdapterId))
        {
            var intranet = adapters.FirstOrDefault(adapter => adapter.IsConnected && !adapter.IsWireless);
            if (intranet is not null)
            {
                profile.IntranetAdapter = CreateAdapterConfiguration(intranet);
            }
        }

        if (string.IsNullOrWhiteSpace(profile.InternetAdapter.AdapterId))
        {
            var internet = adapters.FirstOrDefault(adapter => adapter.IsConnected && adapter.IsWireless);
            if (internet is not null)
            {
                profile.InternetAdapter = CreateAdapterConfiguration(internet);
            }
        }
    }

    private static AdapterConfiguration CreateAdapterConfiguration(NetworkAdapterInfo adapter)
    {
        return new AdapterConfiguration
        {
            AdapterId = adapter.Id,
            AdapterName = adapter.Name,
            AddressMode = AdapterAddressMode.Dhcp,
            IpAddress = adapter.IpAddress,
            SubnetMask = adapter.SubnetMask,
            Gateway = adapter.Gateway,
            PreferredDns = adapter.DnsServers.ElementAtOrDefault(0) ?? string.Empty,
            AlternateDns = adapter.DnsServers.ElementAtOrDefault(1) ?? string.Empty,
            InterfaceMetric = adapter.InterfaceMetric
        };
    }

    private void RefreshCurrentProfileSummary()
    {
        var profile = GetCurrentProfile();
        if (profile is null)
        {
            CurrentProfileName = "未配置方案";
            CurrentModeText = "未配置";
            AdapterSummary = "请先进入配置";
            return;
        }

        CurrentProfileName = string.IsNullOrWhiteSpace(profile.CustomerName)
            ? profile.ProfileName
            : $"{profile.ProfileName} · {profile.CustomerName}";
        CurrentModeText = GetModeText(profile.NetworkMode);
        AdapterSummary = GetProfileAdapterSummary(profile);
        DefaultRouteSummary = profile.NetworkMode == NetworkMode.Single
            ? "单网：不调整默认路由"
            : $"默认出口：{BlankToDash(profile.InternetAdapter.AdapterName)}";
        IntranetRouteSummary = RouteTargetHelper.CreateSummary(profile);
        CheckTargetSummary = profile.NetworkMode == NetworkMode.Single
            ? $"检测：{BlankToDash(profile.IntranetCheckTarget)}"
            : $"检测：内 {BlankToDash(profile.IntranetCheckTarget)} / 外 {BlankToDash(profile.InternetCheckTarget)}";
    }

    private SiteProfile? GetCurrentProfile()
    {
        return _siteProfiles.FirstOrDefault(profile => profile.Id == _currentProfileId) ?? _siteProfiles.FirstOrDefault();
    }

    private ActiveNetworkSession? CreateActiveSession(SiteProfile profile)
    {
        var adapters = _networkAdapterService.GetAdapters();
        var intranetAdapter = adapters.FirstOrDefault(adapter => adapter.Id == profile.IntranetAdapter.AdapterId);
        if (intranetAdapter is null)
        {
            return null;
        }

        var settings = _appSettingsStore.Load();
        var session = new ActiveNetworkSession
        {
            ProfileId = profile.Id,
            NetworkMode = profile.NetworkMode,
            RestoreAdaptersOnClose = profile.NetworkMode == NetworkMode.Dual || settings.RestoreSingleModeOnClose,
            OriginalIntranetAdapter = _networkConfigurationService.CreateConfigurationFromAdapter(intranetAdapter)
        };

        if (profile.NetworkMode == NetworkMode.Dual)
        {
            var internetAdapter = adapters.FirstOrDefault(adapter => adapter.Id == profile.InternetAdapter.AdapterId);
            if (internetAdapter is null)
            {
                return null;
            }

            session.OriginalInternetAdapter = _networkConfigurationService.CreateConfigurationFromAdapter(internetAdapter);
        }

        return session;
    }

    private async Task<bool> RestoreAdapterConfigurationsAsync(ActiveNetworkSession session)
    {
        var success = true;
        if (session.OriginalIntranetAdapter is not null)
        {
            var originalAdapter = session.OriginalIntranetAdapter;
            var result = await Task.Run(() => _networkConfigurationService.RestoreConfiguration(originalAdapter));
            success &= result.Success;
            _debugLogService.Add("网卡恢复", originalAdapter.AdapterName, "原始配置", originalAdapter.AdapterName, result.Success ? "成功" : "失败", result.Message);
        }

        if (session.NetworkMode == NetworkMode.Dual && session.OriginalInternetAdapter is not null)
        {
            var originalAdapter = session.OriginalInternetAdapter;
            var result = await Task.Run(() => _networkConfigurationService.RestoreConfiguration(originalAdapter));
            success &= result.Success;
            _debugLogService.Add("网卡恢复", originalAdapter.AdapterName, "原始配置", originalAdapter.AdapterName, result.Success ? "成功" : "失败", result.Message);
        }

        return success;
    }

    private async Task RollbackFailedEnableAsync(ActiveNetworkSession session, IEnumerable<RouteRule> routeRules, string failureMessage)
    {
        var cleanupSuccess = true;
        var rules = routeRules.Where(rule => !string.IsNullOrWhiteSpace(rule.Destination)).ToList();
        if (rules.Count > 0)
        {
            SetOperationStage("回滚已应用路由", "启用未完成，正在清理已经写入的内网路由。");
            await Task.Yield();
            var routeCleanupResult = await Task.Run(() => _routeService.RemoveRoutes(rules));
            cleanupSuccess = routeCleanupResult.Success;
            _debugLogService.Add("启用失败回滚", $"{rules.Count} 条规则", "清理内网路由", "-", routeCleanupResult.Success ? "成功" : "失败", routeCleanupResult.Message);
        }

        SetOperationStage("恢复网卡配置", "启用未完成，正在恢复启用前的网卡配置。");
        await Task.Yield();
        var restoreSuccess = await RestoreAdapterConfigurationsAsync(session);
        if (cleanupSuccess && restoreSuccess)
        {
            _activeSessionStore.Clear();
            StatusDetail = $"启用失败，已回滚本次修改：{failureMessage}";
            return;
        }

        StatusDetail = $"启用失败，且回滚未完全成功：{failureMessage}";
    }

    private RouteOperationResult ApplyAdapterConfigurations(SiteProfile profile)
    {
        var result = profile.NetworkMode == NetworkMode.Dual
            ? _networkConfigurationService.ApplyDualModeIntranetConfiguration(profile.IntranetAdapter)
            : _networkConfigurationService.ApplyConfiguration(profile.IntranetAdapter);
        if (!result.Success)
        {
            return result;
        }

        if (profile.NetworkMode == NetworkMode.Dual)
        {
            var internetResult = _networkConfigurationService.ApplyConfiguration(profile.InternetAdapter);
            if (!internetResult.Success)
            {
                return internetResult;
            }
        }

        return new RouteOperationResult { Success = true, Message = "网卡配置已应用" };
    }

    private RouteOperationResult ApplyRouteIfNeeded(SiteProfile profile)
    {
        if (profile.NetworkMode == NetworkMode.Single)
        {
            return new RouteOperationResult { Success = true, Message = "单网模式无需应用分流路由" };
        }

        var adapter = _networkAdapterService.GetAdapters().FirstOrDefault(item => item.Id == profile.IntranetAdapter.AdapterId);
        var configuredGateway = profile.IntranetAdapter.AddressMode == AdapterAddressMode.Static
            ? profile.IntranetAdapter.Gateway
            : string.Empty;
        if (adapter is null)
        {
            return new RouteOperationResult { Success = false, Message = "未找到内网网卡" };
        }

        var targets = RouteTargetHelper.GetEffectiveTargets(profile, adapter);
        return _routeService.ApplyRoutes(targets.Select(target => target.Cidr), adapter, configuredGateway);
    }

    private RouteOperationResult ApplyInterfaceMetricsIfNeeded(SiteProfile profile)
    {
        if (profile.NetworkMode == NetworkMode.Single)
        {
            return new RouteOperationResult { Success = true, Message = "单网模式无需调整接口跃点数" };
        }

        var intranetResult = _networkConfigurationService.SetInterfaceMetric(profile.IntranetAdapter.AdapterName, 5000);
        if (!intranetResult.Success)
        {
            return new RouteOperationResult { Success = false, Message = $"内网网卡跃点数设置失败：{intranetResult.Message}" };
        }

        var intranetAdapter = _networkAdapterService.GetAdapters().FirstOrDefault(item => item.Id == profile.IntranetAdapter.AdapterId);
        if (intranetAdapter is not null)
        {
            var defaultRouteResult = _routeService.RemoveDefaultRoute(intranetAdapter);
            if (!defaultRouteResult.Success)
            {
                return new RouteOperationResult { Success = false, Message = $"内网默认路由清理失败：{defaultRouteResult.Message}" };
            }
        }

        var internetResult = _networkConfigurationService.SetInterfaceMetric(profile.InternetAdapter.AdapterName, 10);
        if (!internetResult.Success)
        {
            return new RouteOperationResult { Success = false, Message = $"外网网卡跃点数设置失败：{internetResult.Message}" };
        }

        if (intranetAdapter is not null && _routeService.HasActiveDefaultRoute(intranetAdapter))
        {
            var retryResult = _routeService.RemoveDefaultRoute(intranetAdapter);
            if (!retryResult.Success)
            {
                return new RouteOperationResult { Success = false, Message = $"内网默认路由复查清理失败：{retryResult.Message}" };
            }
        }

        return new RouteOperationResult { Success = true, Message = "已设置外网默认路由优先，内网目标仍走内网路由" };
    }

    private async Task<bool> RunConnectionCheckAsync(SiteProfile profile)
    {
        try
        {
            SetOperationStage("检测网络连通性", "正在检测当前方案的网络可达性。");
            CheckStatus = profile.NetworkMode == NetworkMode.Single ? "正在检测单网连接..." : "正在检测内网和外网...";
            var result = await _connectionCheckService.CheckAsync(profile);
            CheckStatus = result.Message;
            StatusDetail = CreateConnectionCheckDetail(profile, result.Message);
            _debugLogService.Add("连接检测", profile.NetworkMode == NetworkMode.Single ? profile.IntranetCheckTarget : $"{profile.IntranetCheckTarget} / {profile.InternetCheckTarget}", profile.NetworkMode == NetworkMode.Single ? "单网检测" : "双网检测", GetProfileAdapterSummary(profile), result.Message.Contains("正常") || result.Message.Contains("连通") ? "成功" : "异常", result.Message);
            return result.Message.Contains("正常") || result.Message.Contains("连通");
        }
        catch (Exception exception)
        {
            CheckStatus = "连接检测异常";
            StatusDetail = $"连接检测异常：{exception.Message}";
            _debugLogService.Add("连接检测", profile.ProfileName, GetModeText(profile.NetworkMode), GetProfileAdapterSummary(profile), "异常", exception.Message);
            return false;
        }
    }

    private void SetOperationStage(string stage, string detail)
    {
        OperationStageTitle = stage;
        OperationStageDetail = detail;
        CheckStatus = stage;
        StatusDetail = detail;
        _operationProgressWindow?.UpdateStage(stage, detail);
        _debugLogService.Add("阶段", stage, CurrentModeText, AdapterSummary, "进行中", detail);
    }

    private void BeginOperationProgress(string title)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            if (_operationProgressWindow is not null)
            {
                _operationProgressWindow.Close();
                _operationProgressWindow = null;
            }

            _operationProgressWindow = new OperationProgressWindow(title)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            _operationProgressWindow.Closed += (_, _) => _operationProgressWindow = null;
            _operationProgressWindow.Show();
        });
    }

    private void CompleteOperationProgress(bool success, string detail)
    {
        _operationProgressWindow?.Complete(success, detail);
    }

    private async Task<bool> RunRequiredScriptHookAsync(ScriptHookStage stage)
    {
        if (!_scriptHookService.HasHook(stage))
        {
            return true;
        }

        var stageName = ScriptHookService.GetStageName(stage);
        SetOperationStage(stageName, $"正在运行系统配置中的{stageName}。");
        var result = await _scriptHookService.RunAsync(stage);
        if (result.Success)
        {
            return true;
        }

        StatusDetail = $"{stageName}执行失败，已取消继续操作：{result.Message}";
        CheckStatus = "脚本钩子失败";
        return false;
    }

    private async Task RunOptionalScriptHookAsync(ScriptHookStage stage)
    {
        if (!_scriptHookService.HasHook(stage))
        {
            return;
        }

        var stageName = ScriptHookService.GetStageName(stage);
        var previousStatusDetail = StatusDetail;
        var previousCheckStatus = CheckStatus;
        SetOperationStage(stageName, $"正在运行系统配置中的{stageName}。");
        var result = await _scriptHookService.RunAsync(stage);
        if (!result.Success)
        {
            StatusDetail = $"{stageName}执行失败：{result.Message}";
            CheckStatus = "脚本钩子失败";
            return;
        }

        StatusDetail = previousStatusDetail;
        CheckStatus = previousCheckStatus;
    }

    private static string CreateConnectionCheckDetail(SiteProfile profile, string resultMessage)
    {
        var target = profile.NetworkMode == NetworkMode.Single
            ? BlankToDash(profile.IntranetCheckTarget)
            : $"内 {BlankToDash(profile.IntranetCheckTarget)} / 外 {BlankToDash(profile.InternetCheckTarget)}";
        return $"{resultMessage}；检测目标：{target}";
    }

    private void StartRouteDriftGuard()
    {
        DriftGuardStatus = "路由守护运行中";
        if (!_routeDriftTimer.IsEnabled)
        {
            _routeDriftTimer.Start();
        }
    }

    private void StopRouteDriftGuard()
    {
        if (_routeDriftTimer.IsEnabled)
        {
            _routeDriftTimer.Stop();
        }
    }

    private async void OnRouteDriftTimerTick(object? sender, EventArgs e)
    {
        try
        {
            if (_isRepairingRouteDrift)
            {
                return;
            }

            var profile = GetCurrentProfile();
            if (!IsDualModeEnabled || profile is not { NetworkMode: NetworkMode.Dual })
            {
                StopRouteDriftGuard();
                DriftGuardStatus = "路由守护未启用";
                return;
            }

            var intranetAdapter = _networkAdapterService.GetAdapters().FirstOrDefault(adapter => adapter.Id == profile.IntranetAdapter.AdapterId);
            if (intranetAdapter is null)
            {
                DriftGuardStatus = "路由守护：内网网卡不存在";
                _debugLogService.Add("路由守护", "内网网卡", "漂移检查", "-", "异常", "内网网卡当前不存在");
                return;
            }

            if (_routeService.HasActiveDefaultRoute(intranetAdapter))
            {
                _isRepairingRouteDrift = true;
                DriftGuardStatus = "路由守护：正在清理内网默认路由";
                _debugLogService.Add("路由守护", "0.0.0.0/0", "内网默认路由", intranetAdapter.Name, "警告", "检测到内网默认路由重新出现，正在自动清理");
                StatusDetail = "检测到内网默认路由重新出现，DualNet 正在自动清理";

                try
                {
                    var repairResult = await Task.Run(() => _routeService.RemoveDefaultRoute(intranetAdapter));
                    DriftGuardStatus = repairResult.Success ? "路由守护：已清理漂移" : "路由守护：清理失败";
                    StatusDetail = repairResult.Success
                        ? "已自动清理内网默认路由漂移，外网默认出口保持外网网卡"
                        : $"内网默认路由自动清理失败：{repairResult.Message}";
                    _debugLogService.Add("路由守护", "0.0.0.0/0", "自动清理", intranetAdapter.Name, repairResult.Success ? "成功" : "失败", repairResult.Message);
                }
                finally
                {
                    _isRepairingRouteDrift = false;
                }

                return;
            }

            DriftGuardStatus = "路由守护正常";
        }
        catch (Exception exception)
        {
            _isRepairingRouteDrift = false;
            DriftGuardStatus = "路由守护异常";
            _debugLogService.Add("路由守护", "异常", "漂移检查", "-", "失败", exception.Message);
        }
    }

    private static string GetProfileAdapterSummary(SiteProfile profile)
    {
        var intranet = string.IsNullOrWhiteSpace(profile.IntranetAdapter.AdapterName) ? "网卡未选" : profile.IntranetAdapter.AdapterName;
        if (profile.NetworkMode == NetworkMode.Single)
        {
            return intranet;
        }

        var internet = string.IsNullOrWhiteSpace(profile.InternetAdapter.AdapterName) ? "外网未选" : profile.InternetAdapter.AdapterName;
        return $"{intranet} / {internet}";
    }

    private static string GetModeText(NetworkMode mode)
    {
        return mode == NetworkMode.Single ? "单网模式" : "双网模式";
    }

    private static string BlankToDash(string value) => string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
}

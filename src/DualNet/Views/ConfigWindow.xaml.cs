using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DualNet.Models;
using DualNet.Services;
using WpfBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;
using WpfControl = System.Windows.Controls.Control;
using ComboBox = System.Windows.Controls.ComboBox;
using ComboBoxItem = System.Windows.Controls.ComboBoxItem;
using SelectionChangedEventArgs = System.Windows.Controls.SelectionChangedEventArgs;
using TextBox = System.Windows.Controls.TextBox;

namespace DualNet.Views;

public partial class ConfigWindow : Window
{
    private static readonly WpfBrush ErrorBrush = new SolidColorBrush(MediaColor.FromRgb(0xFF, 0x7A, 0x7A));
    private readonly NetworkAdapterService _adapterService = new();
    private readonly NetworkConfigurationService _configurationService = new();
    private readonly SiteProfileStore _profileStore = new();
    private readonly List<NetworkAdapterInfo> _adapters;
    private readonly List<SiteProfile> _profiles;
    private readonly SiteProfile _profile;
    private readonly bool _isNewProfile;
    private bool _isLoading;

    public ConfigWindow()
        : this(null)
    {
    }

    public ConfigWindow(string? profileId)
    {
        InitializeComponent();
        _adapters = _adapterService.GetAdapters().ToList();
        _profiles = _profileStore.LoadProfiles().ToList();
        var profile = string.IsNullOrWhiteSpace(profileId) ? null : _profiles.FirstOrDefault(item => item.Id == profileId);
        _isNewProfile = profile is null;
        _profile = profile ?? CreateNewProfile();
        LoadAdapters();
        LoadProfile();
    }

    private static SiteProfile CreateNewProfile()
    {
        return new SiteProfile
        {
            ProfileName = "新建现场方案",
            CustomerName = "未绑定单位"
        };
    }

    private void LoadAdapters()
    {
        IntranetAdapterBox.ItemsSource = _adapters;
        InternetAdapterBox.ItemsSource = _adapters;
    }

    private void LoadProfile()
    {
        _isLoading = true;
        ProfileNameBox.Text = string.IsNullOrWhiteSpace(_profile.ProfileName) ? "默认现场方案" : _profile.ProfileName;
        CustomerNameBox.Text = _profile.CustomerName;
        IntranetCidrBox.Text = RouteTargetHelper.FormatForEdit(_profile);
        NotesBox.Text = _profile.Notes;
        LockProfileBox.IsChecked = _profile.IsLocked;
        IntranetCheckTargetBox.Text = string.IsNullOrWhiteSpace(_profile.IntranetCheckTarget) ? "10.1.1.1" : _profile.IntranetCheckTarget;
        InternetCheckTargetBox.Text = string.IsNullOrWhiteSpace(_profile.InternetCheckTarget) ? "223.5.5.5" : _profile.InternetCheckTarget;
        SelectMode(_profile.NetworkMode);
        SelectAdapter(IntranetAdapterBox, _profile.IntranetAdapter.AdapterId);
        SelectAdapter(InternetAdapterBox, _profile.InternetAdapter.AdapterId);
        LoadAdapterConfiguration(_profile.IntranetAdapter, true);
        LoadAdapterConfiguration(_profile.InternetAdapter, false);
        _isLoading = false;
        ExpandIntranet();
        UpdateDhcpFields();
        UpdateModeVisibility();
        UpdateSummaries();
    }

    private void SelectMode(NetworkMode mode)
    {
        foreach (ComboBoxItem item in NetworkModeBox.Items)
        {
            if (string.Equals(item.Tag?.ToString(), mode.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                NetworkModeBox.SelectedItem = item;
                return;
            }
        }

        NetworkModeBox.SelectedIndex = 0;
    }

    private static void SelectAdapter(ComboBox comboBox, string adapterId)
    {
        if (string.IsNullOrWhiteSpace(adapterId))
        {
            comboBox.SelectedIndex = comboBox.Items.Count > 0 ? 0 : -1;
            return;
        }

        foreach (var item in comboBox.Items.OfType<NetworkAdapterInfo>())
        {
            if (item.Id == adapterId)
            {
                comboBox.SelectedItem = item;
                return;
            }
        }

        comboBox.SelectedIndex = comboBox.Items.Count > 0 ? 0 : -1;
    }

    private void LoadAdapterConfiguration(AdapterConfiguration configuration, bool isIntranet)
    {
        var dhcpBox = isIntranet ? IntranetDhcpBox : InternetDhcpBox;
        var ipBox = isIntranet ? IntranetIpBox : InternetIpBox;
        var maskBox = isIntranet ? IntranetMaskBox : InternetMaskBox;
        var gatewayBox = isIntranet ? IntranetGatewayBox : InternetGatewayBox;
        var preferredDnsBox = isIntranet ? IntranetPreferredDnsBox : InternetPreferredDnsBox;
        var alternateDnsBox = isIntranet ? IntranetAlternateDnsBox : InternetAlternateDnsBox;

        dhcpBox.IsChecked = configuration.AddressMode == AdapterAddressMode.Dhcp;
        ipBox.Text = configuration.IpAddress;
        maskBox.Text = configuration.SubnetMask;
        gatewayBox.Text = configuration.Gateway;
        preferredDnsBox.Text = configuration.PreferredDns;
        alternateDnsBox.Text = configuration.AlternateDns;
    }

    private void OnIntranetAdapterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && IntranetAdapterBox.SelectedItem is NetworkAdapterInfo adapter)
        {
            LoadAdapterConfiguration(_configurationService.CreateConfigurationFromAdapter(adapter), true);
        }

        UpdateDhcpFields();
        UpdateSummaries();
    }

    private void OnInternetAdapterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && InternetAdapterBox.SelectedItem is NetworkAdapterInfo adapter)
        {
            LoadAdapterConfiguration(_configurationService.CreateConfigurationFromAdapter(adapter), false);
        }

        UpdateDhcpFields();
        UpdateSummaries();
    }

    private void OnDhcpChanged(object sender, RoutedEventArgs e)
    {
        UpdateDhcpFields();
        UpdateSummaries();
    }

    private void OnNetworkModeChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateModeVisibility();
        UpdateSummaries();
    }

    private void UpdateModeVisibility()
    {
        if (InternetConfigCard is null || IntranetSectionTitle is null)
        {
            return;
        }

        var isDualMode = ReadMode() == NetworkMode.Dual;
        IntranetSectionTitle.Text = isDualMode ? "内网配置" : "网卡配置";
        InternetConfigCard.Visibility = isDualMode ? Visibility.Visible : Visibility.Collapsed;
        RouteCidrPanel.Visibility = isDualMode ? Visibility.Visible : Visibility.Collapsed;
        if (!isDualMode)
        {
            if (IntranetCheckTargetBox.Text == "10.1.1.1")
            {
                IntranetCheckTargetBox.Text = "223.5.5.5";
            }

            CollapseInternet();
        }
    }

    private void UpdateDhcpFields()
    {
        IntranetStaticGrid.Visibility = IntranetDhcpBox.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        InternetStaticGrid.Visibility = InternetDhcpBox.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
    }

    private void UpdateSummaries()
    {
        UpdateAdapterSummary(IntranetAdapterBox.SelectedItem as NetworkAdapterInfo, IntranetDhcpBox.IsChecked == true, IntranetIpBox.Text, IntranetCheckTargetBox.Text, IntranetSummaryText, IntranetModeBadge, IntranetIconText);
        UpdateAdapterSummary(InternetAdapterBox.SelectedItem as NetworkAdapterInfo, InternetDhcpBox.IsChecked == true, InternetIpBox.Text, InternetCheckTargetBox.Text, InternetSummaryText, InternetModeBadge, InternetIconText);
    }

    private static void UpdateAdapterSummary(NetworkAdapterInfo? adapter, bool isDhcp, string ipAddress, string checkTarget, TextBlock summary, TextBlock badge, TextBlock icon)
    {
        badge.Text = isDhcp ? "DHCP" : "静态";
        icon.Text = GetAdapterIcon(adapter);
        if (adapter is null)
        {
            summary.Text = "请选择网卡";
            return;
        }

        var effectiveIp = isDhcp ? adapter.IpAddress : ipAddress;
        var ip = string.IsNullOrWhiteSpace(effectiveIp) ? "未获取 IP" : effectiveIp.Trim();
        var target = string.IsNullOrWhiteSpace(checkTarget) ? "未设检测" : $"检测 {checkTarget.Trim()}";
        summary.Text = $"{adapter.Name} / {ip} · {target}";
    }

    private static string GetAdapterIcon(NetworkAdapterInfo? adapter)
    {
        if (adapter is null)
        {
            return "⌁";
        }

        if (adapter.IsWireless)
        {
            return "◜≋◝";
        }

        var name = $"{adapter.Name} {adapter.Description}";
        return name.Contains("Ethernet", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("以太网", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("有线", StringComparison.OrdinalIgnoreCase)
            ? "⇄"
            : "◇";
    }
    private void OnIntranetHeaderClick(object sender, RoutedEventArgs e) => ExpandIntranet();

    private void OnInternetHeaderClick(object sender, RoutedEventArgs e) => ExpandInternet();

    private void OnIntranetCardClick(object sender, MouseButtonEventArgs e)
    {
        if (!IsInsideEditor(e.OriginalSource as DependencyObject, IntranetEditorPanel))
        {
            ExpandIntranet();
        }
    }

    private void OnInternetCardClick(object sender, MouseButtonEventArgs e)
    {
        if (!IsInsideEditor(e.OriginalSource as DependencyObject, InternetEditorPanel))
        {
            ExpandInternet();
        }
    }

    private static bool IsInsideEditor(DependencyObject? source, DependencyObject editor)
    {
        while (source is not null)
        {
            if (ReferenceEquals(source, editor))
            {
                return true;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return false;
    }

    private void ExpandIntranet()
    {
        ShowEditorPanel(IntranetEditorPanel);
        IntranetChevron.Text = "⌄";
        CollapseInternet();
    }

    private void ExpandInternet()
    {
        ShowEditorPanel(InternetEditorPanel);
        InternetChevron.Text = "⌄";
        HideEditorPanel(IntranetEditorPanel);
        IntranetChevron.Text = "›";
    }

    private void CollapseInternet()
    {
        HideEditorPanel(InternetEditorPanel);
        InternetChevron.Text = "›";
    }

    private static void ShowEditorPanel(FrameworkElement panel)
    {
        panel.Visibility = Visibility.Visible;
        panel.Opacity = 0;
        var translate = EnsureTranslateTransform(panel);
        translate.Y = 6;

        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        panel.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150)) { EasingFunction = easing });
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(150)) { EasingFunction = easing });
    }

    private static void HideEditorPanel(FrameworkElement panel)
    {
        panel.BeginAnimation(OpacityProperty, null);
        var translate = EnsureTranslateTransform(panel);
        translate.BeginAnimation(TranslateTransform.YProperty, null);
        panel.Opacity = 0;
        translate.Y = 6;
        panel.Visibility = Visibility.Collapsed;
    }

    private static TranslateTransform EnsureTranslateTransform(FrameworkElement panel)
    {
        if (panel.RenderTransform is TranslateTransform translate)
        {
            return translate;
        }

        translate = new TranslateTransform();
        panel.RenderTransform = translate;
        return translate;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ClearValidationState();
        if (!ValidateForm())
        {
            return;
        }

        var mode = ReadMode();
        var intranetAdapter = (NetworkAdapterInfo)IntranetAdapterBox.SelectedItem;
        var internetAdapter = InternetAdapterBox.SelectedItem as NetworkAdapterInfo ?? intranetAdapter;

        _profile.ProfileName = ProfileNameBox.Text.Trim();
        _profile.CustomerName = CustomerNameBox.Text.Trim();
        _profile.NetworkMode = mode;
        _profile.IntranetRouteTargets = ResolveIntranetRouteTargets(mode);
        _profile.IntranetCidr = ResolveIntranetCidr(mode);
        _profile.IntranetCheckTarget = IntranetCheckTargetBox.Text.Trim();
        _profile.InternetCheckTarget = mode == NetworkMode.Single
            ? IntranetCheckTargetBox.Text.Trim()
            : InternetCheckTargetBox.Text.Trim();
        _profile.Notes = NotesBox.Text.Trim();
        _profile.IsLocked = LockProfileBox.IsChecked == true;
        _profile.IntranetAdapter = ReadAdapterConfiguration(intranetAdapter, true);
        _profile.InternetAdapter = ReadAdapterConfiguration(internetAdapter, false);
        if (_isNewProfile)
        {
            _profiles.Add(_profile);
            _profileStore.SaveCurrentProfileId(_profile.Id);
        }

        _profileStore.SaveProfiles(_profiles);
        DialogResult = true;
    }

    private string ResolveIntranetCidr(NetworkMode mode)
    {
        if (mode == NetworkMode.Single)
        {
            return string.Empty;
        }

        var explicitTarget = _profile.IntranetRouteTargets.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(explicitTarget?.Cidr))
        {
            return explicitTarget.Cidr;
        }

        return string.Empty;
    }

    private List<IntranetRouteTarget> ResolveIntranetRouteTargets(NetworkMode mode)
    {
        if (mode == NetworkMode.Single || string.IsNullOrWhiteSpace(IntranetCidrBox.Text))
        {
            return [];
        }

        return RouteTargetHelper.TryParseEditText(IntranetCidrBox.Text, out var targets, out _)
            ? targets
            : [];
    }

    private bool ValidateForm()
    {
        if (IsBlank(ProfileNameBox.Text))
        {
            Fail(ProfileNameBox, "请填写方案名称");
            return false;
        }

        var mode = ReadMode();
        if (IntranetAdapterBox.SelectedItem is not NetworkAdapterInfo)
        {
            ExpandIntranet();
            Fail(IntranetAdapterBox, mode == NetworkMode.Dual ? "请选择内网网卡" : "请选择网卡");
            return false;
        }

        if (IntranetDhcpBox.IsChecked != true && !ValidateStaticFields(true))
        {
            return false;
        }

        if (!ValidateCheckTarget(IntranetCheckTargetBox, mode == NetworkMode.Dual ? "内网检测目标" : "检测目标"))
        {
            return false;
        }

        if (mode == NetworkMode.Dual)
        {
            if (!ValidateRouteTargets())
            {
                return false;
            }

            if (InternetAdapterBox.SelectedItem is not NetworkAdapterInfo)
            {
                ExpandInternet();
                Fail(InternetAdapterBox, "请选择外网网卡");
                return false;
            }

            if (InternetDhcpBox.IsChecked != true && !ValidateStaticFields(false))
            {
                return false;
            }

            if (!ValidateCheckTarget(InternetCheckTargetBox, "外网检测目标"))
            {
                return false;
            }
        }

        StatusText.Text = string.Empty;
        return true;
    }

    private bool ValidateRouteTargets()
    {
        if (string.IsNullOrWhiteSpace(IntranetCidrBox.Text))
        {
            return true;
        }

        if (!RouteTargetHelper.TryParseEditText(IntranetCidrBox.Text, out var targets, out var message))
        {
            RouteOptionsExpander.IsExpanded = true;
            Fail(IntranetCidrBox, $"内网路由规则无效：{message}");
            return false;
        }

        if (RouteTargetHelper.HasOverlappingTargets(targets, out var overlapMessage))
        {
            RouteOptionsExpander.IsExpanded = true;
            Fail(IntranetCidrBox, overlapMessage);
            return false;
        }

        if (RouteTargetHelper.HasTooBroadTarget(targets, out var broadMessage))
        {
            RouteOptionsExpander.IsExpanded = true;
            Fail(IntranetCidrBox, broadMessage);
            return false;
        }

        return true;
    }

    private bool ValidateStaticFields(bool isIntranet)
    {
        if (isIntranet)
        {
            ExpandIntranet();
            return ValidateRequired(IntranetIpBox, "请填写内网 IP 地址")
                && ValidateRequired(IntranetMaskBox, "请填写内网子网掩码")
                && ValidateRequired(IntranetGatewayBox, "请填写内网默认网关")
                && ValidateRequired(IntranetPreferredDnsBox, "请填写内网首选 DNS");
        }

        ExpandInternet();
        return ValidateRequired(InternetIpBox, "请填写外网 IP 地址")
            && ValidateRequired(InternetMaskBox, "请填写外网子网掩码")
            && ValidateRequired(InternetGatewayBox, "请填写外网默认网关")
            && ValidateRequired(InternetPreferredDnsBox, "请填写外网首选 DNS");
    }

    private bool ValidateCheckTarget(TextBox textBox, string label)
    {
        if (ConnectionTargetHelper.IsSupportedTargetFormat(textBox.Text, out var message))
        {
            return true;
        }

        if (ReferenceEquals(textBox, InternetCheckTargetBox))
        {
            ExpandInternet();
        }
        else
        {
            ExpandIntranet();
        }

        Fail(textBox, $"{label}格式无效：{message}");
        return false;
    }

    private bool ValidateRequired(TextBox textBox, string message)
    {
        if (!IsBlank(textBox.Text))
        {
            return true;
        }

        Fail(textBox, message);
        return false;
    }

    private void Fail(WpfControl control, string message)
    {
        control.BorderBrush = ErrorBrush;
        control.BorderThickness = new Thickness(1.5);
        StatusText.Text = message;
        control.Focus();
        control.BringIntoView();
    }

    private void ClearValidationState()
    {
        foreach (var control in new WpfControl[] { ProfileNameBox, IntranetAdapterBox, InternetAdapterBox, IntranetIpBox, IntranetMaskBox, IntranetGatewayBox, IntranetPreferredDnsBox, IntranetCheckTargetBox, IntranetCidrBox, InternetIpBox, InternetMaskBox, InternetGatewayBox, InternetPreferredDnsBox, InternetCheckTargetBox })
        {
            control.ClearValue(WpfControl.BorderBrushProperty);
            control.ClearValue(WpfControl.BorderThicknessProperty);
        }
    }

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private NetworkMode ReadMode()
    {
        if (NetworkModeBox.SelectedItem is ComboBoxItem item &&
            Enum.TryParse<NetworkMode>(item.Tag?.ToString(), out var mode))
        {
            return mode;
        }

        return NetworkMode.Dual;
    }

    private AdapterConfiguration ReadAdapterConfiguration(NetworkAdapterInfo adapter, bool isIntranet)
    {
        var dhcpBox = isIntranet ? IntranetDhcpBox : InternetDhcpBox;
        var ipBox = isIntranet ? IntranetIpBox : InternetIpBox;
        var maskBox = isIntranet ? IntranetMaskBox : InternetMaskBox;
        var gatewayBox = isIntranet ? IntranetGatewayBox : InternetGatewayBox;
        var preferredDnsBox = isIntranet ? IntranetPreferredDnsBox : InternetPreferredDnsBox;
        var alternateDnsBox = isIntranet ? IntranetAlternateDnsBox : InternetAlternateDnsBox;

        return new AdapterConfiguration
        {
            AdapterId = adapter.Id,
            AdapterName = adapter.Name,
            AddressMode = dhcpBox.IsChecked == true ? AdapterAddressMode.Dhcp : AdapterAddressMode.Static,
            IpAddress = ipBox.Text.Trim(),
            SubnetMask = maskBox.Text.Trim(),
            Gateway = gatewayBox.Text.Trim(),
            PreferredDns = preferredDnsBox.Text.Trim(),
            AlternateDns = alternateDnsBox.Text.Trim()
        };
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

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}


using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using DualNet.Models;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;
using WpfFontFamily = System.Windows.Media.FontFamily;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfOrientation = System.Windows.Controls.Orientation;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace DualNet.Views;

public partial class InfoWindow : Window
{
    private const string ProjectRepositoryUrl = "https://github.com/wuyinsec/DualNet";

    public InfoWindow()
    {
        InitializeComponent();
    }

    public static InfoWindow CreateAboutWindow()
    {
        var window = new InfoWindow();
        window.TitleText.Text = "关于 DualNet";
        window.SubtitleText.Text = "面向现场实施工程师的网络模式控制台";
        window.ContentPanel.Children.Add(CreateBrandCard());
        window.ContentPanel.Children.Add(CreateTextCard(
            "软件定位",
            "DualNet 是一个 Windows 本机网络配置小工具，用于在合规前提下辅助配置双网/单网现场方案。它不是 VPN、代理、隧道或内网穿透工具。"));
        window.ContentPanel.Children.Add(CreateLinkCard(
            "项目主页",
            "查看源码、反馈问题或跟踪后续版本，可以从这里进入 GitHub 仓库。",
            ProjectRepositoryUrl));
        window.ContentPanel.Children.Add(CreateTextCard("作者", "wuyin"));
        return window;
    }

    public static InfoWindow CreateReleaseNotesWindow(IReadOnlyList<ReleaseNote> notes)
    {
        var window = new InfoWindow();
        window.TitleText.Text = "更新日志";
        window.SubtitleText.Text = "按阶段合并展示 DualNet 的产品变化";

        for (var index = 0; index < notes.Count; index++)
        {
            window.ContentPanel.Children.Add(CreateTimelineItem(notes[index], index == 0, index == notes.Count - 1));
        }

        return window;
    }

    public static InfoWindow CreateUsageGuideWindow()
    {
        var window = new InfoWindow
        {
            Width = 560,
            Height = 560,
            MinWidth = 460,
            MinHeight = 420
        };
        window.TitleText.Text = "使用教程";
        window.SubtitleText.Text = "按现场使用顺序：选模式、配方案、启用、检查、恢复";

        window.ContentPanel.Children.Add(CreateTextCard(
            "1. 先选模式",
            "单网模式用于切换一块网卡的 IP/DNS，不写路由；双网模式用于内外网同时访问，外网作为默认出口，内网目标通过内网路由规则命中。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "2. 配置方案",
            "点击主窗口右上角“方案配置”，新建或编辑方案。填写方案名称、网络模式、网卡、DHCP 或静态 IP/DNS、检测目标；双网模式还要填写内网路由规则。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "3. 内网路由规则",
            "双网模式每行一条 CIDR 或 /32，例如 10.30.0.0/16、192.168.50.0/24、10.10.8.23/32。不要把公网网段或不确定的大网段填进去。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "4. 检测目标",
            "公网可填 www.baidu.com 或 URL；内网优先填真实开放的 IP:端口 或 tcp://IP:端口。纯 IP 只会作为 Ping 检测，很多内网服务器禁 Ping。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "5. 启用和关闭",
            "回到主窗口确认方案摘要，点击“点我启动”。成功后显示已连接；需要恢复时点击“点我关闭”。双网会回滚本次路由并尽量恢复网卡，单网默认保留当前网卡配置。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "6. 看是否正常",
            "底部状态看简要结论；齿轮菜单里的网络检测、方案推荐、DNS 诊断和调试日志都是只读工具，不会写网卡、路由或 DNS。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "7. 常见排查",
            "外网慢先看默认路由和 DNS；内网不通先看内网网卡、内网网关、路由规则和检测端口；不确定时生成启用前、启用后、关闭后三次诊断快照。"));
        window.ContentPanel.Children.Add(CreateTextCard(
            "8. 系统配置",
            "系统配置里可设置开机自启动、单网关闭恢复和脚本钩子。脚本钩子默认关闭，只建议使用自己确认安全的本地脚本。"));

        return window;
    }

    public static InfoWindow CreateDiagnosticsWindow(string snapshot)
    {
        var window = new InfoWindow
        {
            Width = 760,
            Height = 560,
            MinWidth = 620,
            MinHeight = 420
        };
        window.TitleText.Text = "网络诊断快照";
        window.SubtitleText.Text = "只读网络状态，用于复测网卡、路由和接口跃点数";
        window.CloseButton.Content = "关闭";

        var textBox = new WpfTextBox
        {
            Text = snapshot,
            IsReadOnly = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new WpfFontFamily("Consolas"),
            FontSize = 12,
            MinHeight = 380,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brush("InputBrush"),
            Foreground = Brush("TextPrimaryBrush"),
            BorderBrush = Brush("InputBorderBrush"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12)
        };

        window.ContentPanel.Children.Add(WrapCard(textBox));
        return window;
    }

    private static UIElement CreateTimelineItem(ReleaseNote note, bool isLatest, bool isLast)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var rail = new Grid();
        rail.Children.Add(new Border
        {
            Width = 2,
            Margin = new Thickness(0, 18, 0, isLast ? 18 : -12),
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            Background = Brush("BorderBrush")
        });
        rail.Children.Add(new Border
        {
            Width = isLatest ? 14 : 10,
            Height = isLatest ? 14 : 10,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Background = isLatest ? Brush("AccentBrush") : Brush("TextMutedBrush")
        });
        row.Children.Add(rail);

        var card = CreateCard();
        card.Children.Add(new TextBlock
        {
            Text = $"{note.Version}  ·  {note.Date}",
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = isLatest ? Brush("AccentBrush") : Brush("TextMutedBrush")
        });
        card.Children.Add(new TextBlock
        {
            Text = note.Title,
            Margin = new Thickness(0, 8, 0, 6),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("TextPrimaryBrush")
        });

        foreach (var item in note.Items)
        {
            card.Children.Add(new TextBlock
            {
                Text = "• " + item,
                Margin = new Thickness(0, 4, 0, 0),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brush("TextMutedBrush")
            });
        }

        var wrapped = WrapCard(card);
        if (isLatest)
        {
            wrapped.BorderBrush = Brush("AccentBrush");
        }

        Grid.SetColumn(wrapped, 1);
        row.Children.Add(wrapped);
        return row;
    }

    private static UIElement CreateBrandCard()
    {
        var card = CreateCard();
        var row = new StackPanel { Orientation = WpfOrientation.Horizontal };
        row.Children.Add(new Border
        {
            Width = 44,
            Height = 44,
            CornerRadius = new CornerRadius(13),
            Background = Brush("AccentSoftBrush"),
            Child = new TextBlock
            {
                Text = "D",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = WpfHorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brush("AccentBrush")
            }
        });
        var text = new StackPanel { Margin = new Thickness(12, 2, 0, 0) };
        text.Children.Add(new TextBlock
        {
            Text = "DualNet",
            FontSize = 19,
            FontWeight = FontWeights.Bold,
            Foreground = Brush("TextPrimaryBrush")
        });
        text.Children.Add(new TextBlock
        {
            Text = "网络模式控制台",
            Margin = new Thickness(0, 3, 0, 0),
            FontSize = 12,
            Foreground = Brush("TextMutedBrush")
        });
        row.Children.Add(text);
        card.Children.Add(row);
        return WrapCard(card);
    }

    private static UIElement CreateTextCard(string title, string body)
    {
        var card = CreateCard();
        card.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("TextPrimaryBrush")
        });
        card.Children.Add(new TextBlock
        {
            Text = body,
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("TextMutedBrush")
        });
        return WrapCard(card);
    }

    private static UIElement CreateLinkCard(string title, string body, string url)
    {
        var card = CreateCard();
        card.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("TextPrimaryBrush")
        });
        card.Children.Add(new TextBlock
        {
            Text = body,
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("TextMutedBrush")
        });

        var linkText = new TextBlock
        {
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
        var link = new Hyperlink
        {
            NavigateUri = new Uri(url)
        };
        link.Inlines.Add(url);
        link.RequestNavigate += OnLinkRequestNavigate;
        linkText.Inlines.Add(link);
        card.Children.Add(linkText);
        return WrapCard(card);
    }

    private static StackPanel CreateCard() => new();

    private static Border WrapCard(UIElement child) => new()
    {
        Margin = new Thickness(0, 0, 0, 10),
        Padding = new Thickness(16),
        CornerRadius = new CornerRadius(14),
        Background = Brush("CardBrush"),
        BorderBrush = Brush("BorderBrush"),
        BorderThickness = new Thickness(1),
        Child = child
    };

    private static WpfBrush Brush(string key) => (WpfBrush)WpfApplication.Current.FindResource(key);

    private static void OnLinkRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri)
            {
                UseShellExecute = true
            });
            e.Handled = true;
        }
        catch
        {
            // If the system cannot open a browser, keep the URL visible for manual copy.
        }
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
        Close();
    }
}

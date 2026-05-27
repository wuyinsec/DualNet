using System.Windows;
using System.Windows.Media;
using WpfApplication = System.Windows.Application;
using MediaColor = System.Windows.Media.Color;
using MediaColors = System.Windows.Media.Colors;

namespace DualNet.Services;

public enum AppTheme
{
    Dark,
    Light
}

public sealed class AppThemeService
{
    private static readonly Dictionary<string, MediaColor> DarkColors = new()
    {
        ["AppBackgroundBrush"] = MediaColor.FromRgb(0x10, 0x13, 0x1A),
        ["CardBrush"] = MediaColor.FromRgb(0x17, 0x1C, 0x26),
        ["PanelBrush"] = MediaColor.FromRgb(0x20, 0x27, 0x34),
        ["BorderBrush"] = MediaColor.FromRgb(0x29, 0x32, 0x41),
        ["AccentBrush"] = MediaColor.FromRgb(0x4F, 0xE0, 0xB6),
        ["AccentSoftBrush"] = MediaColor.FromRgb(0x15, 0x35, 0x32),
        ["TextPrimaryBrush"] = MediaColor.FromRgb(0xF5, 0xF7, 0xFA),
        ["TextMutedBrush"] = MediaColor.FromRgb(0x9A, 0xA5, 0xB5),
        ["ControlBrush"] = MediaColor.FromRgb(0x1B, 0x22, 0x30),
        ["ControlHoverBrush"] = MediaColor.FromRgb(0x24, 0x2E, 0x40),
        ["ControlBorderBrush"] = MediaColor.FromRgb(0x30, 0x3A, 0x4D),
        ["InputBrush"] = MediaColor.FromRgb(0x11, 0x18, 0x21),
        ["InputBackgroundBrush"] = MediaColor.FromRgb(0x11, 0x18, 0x21),
        ["InputDisabledBrush"] = MediaColor.FromRgb(0x0B, 0x10, 0x18),
        ["InputDisabledTextBrush"] = MediaColor.FromRgb(0x58, 0x64, 0x76),
        ["PrimaryButtonBrush"] = MediaColor.FromRgb(0x55, 0xDD, 0xB8),
        ["PrimaryButtonHoverBrush"] = MediaColor.FromRgb(0x67, 0xEB, 0xC8),
        ["PrimaryButtonInactiveBrush"] = MediaColor.FromRgb(0x22, 0x31, 0x48),
        ["PrimaryButtonInactiveHoverBrush"] = MediaColor.FromRgb(0x2A, 0x3B, 0x55),
        ["PrimaryButtonBusyBrush"] = MediaColor.FromRgb(0x4B, 0x61, 0x74),
        ["PrimaryButtonIconBrush"] = MediaColor.FromRgb(0x35, 0xB9, 0x9C),
        ["PrimaryButtonTextBrush"] = MediaColor.FromRgb(0x06, 0x15, 0x14),
        ["PrimaryButtonMutedTextBrush"] = MediaColor.FromRgb(0x1E, 0x4E, 0x49),
        ["AdapterRowBrush"] = MediaColor.FromRgb(0x14, 0x1C, 0x25),
        ["AdapterRowBorderBrush"] = MediaColor.FromRgb(0x29, 0x47, 0x50),
        ["PillBrush"] = MediaColor.FromRgb(0x14, 0x2C, 0x2B),
        ["FooterBrush"] = MediaColor.FromRgb(0x0D, 0x12, 0x19),
        ["FooterBorderBrush"] = MediaColor.FromRgb(0x20, 0x28, 0x38),
        ["DebugHeaderBrush"] = MediaColor.FromRgb(0x11, 0x17, 0x22),
        ["DebugRowBrush"] = MediaColor.FromRgb(0x14, 0x1B, 0x26),
        ["DebugAltRowBrush"] = MediaColor.FromRgb(0x10, 0x16, 0x1F),
        ["DebugSelectedBrush"] = MediaColor.FromRgb(0x20, 0x34, 0x4A),
        ["DebugCellBorderBrush"] = MediaColor.FromRgb(0x25, 0x2E, 0x3E),
        ["SmallActionBrush"] = MediaColor.FromRgb(0x1F, 0x33, 0x48),
        ["SmallActionHoverBrush"] = MediaColor.FromRgb(0x27, 0x40, 0x5A),
        ["SmallActionBorderBrush"] = MediaColor.FromRgb(0x31, 0x48, 0x60),
        ["SecondaryHoverBrush"] = MediaColor.FromRgb(0x1D, 0x26, 0x35),
        ["PermissionBorderBrush"] = MediaColor.FromRgb(0x31, 0x48, 0x60),
        ["PermissionHoverBrush"] = MediaColor.FromRgb(0x1E, 0x29, 0x38),
        ["InputBorderBrush"] = MediaColor.FromRgb(0x31, 0x41, 0x55),
        ["InputHoverBorderBrush"] = MediaColor.FromRgb(0x46, 0x6A, 0x86),
        ["InputDisabledBorderBrush"] = MediaColor.FromRgb(0x1B, 0x24, 0x32),
        ["OverlayBrush"] = MediaColor.FromArgb(0xCC, 0x10, 0x13, 0x1A)
    };

    private static readonly Dictionary<string, MediaColor> LightColors = new()
    {
        ["AppBackgroundBrush"] = MediaColor.FromRgb(0xF5, 0xF7, 0xFA),
        ["CardBrush"] = MediaColors.White,
        ["PanelBrush"] = MediaColor.FromRgb(0xF0, 0xF4, 0xF8),
        ["BorderBrush"] = MediaColor.FromRgb(0xDD, 0xE5, 0xEF),
        ["AccentBrush"] = MediaColor.FromRgb(0x0D, 0x74, 0xD8),
        ["AccentSoftBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["TextPrimaryBrush"] = MediaColor.FromRgb(0x1A, 0x24, 0x33),
        ["TextMutedBrush"] = MediaColor.FromRgb(0x68, 0x74, 0x85),
        ["ControlBrush"] = MediaColors.White,
        ["ControlHoverBrush"] = MediaColor.FromRgb(0xED, 0xF5, 0xFF),
        ["ControlBorderBrush"] = MediaColor.FromRgb(0xD4, 0xDE, 0xEA),
        ["InputBrush"] = MediaColors.White,
        ["InputBackgroundBrush"] = MediaColors.White,
        ["InputDisabledBrush"] = MediaColor.FromRgb(0xF0, 0xF3, 0xF6),
        ["InputDisabledTextBrush"] = MediaColor.FromRgb(0x8B, 0x96, 0xA8),
        ["PrimaryButtonBrush"] = MediaColor.FromRgb(0x0D, 0x74, 0xD8),
        ["PrimaryButtonHoverBrush"] = MediaColor.FromRgb(0x0A, 0x66, 0xC0),
        ["PrimaryButtonInactiveBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["PrimaryButtonInactiveHoverBrush"] = MediaColor.FromRgb(0xD6, 0xE8, 0xFF),
        ["PrimaryButtonBusyBrush"] = MediaColor.FromRgb(0x8B, 0xA1, 0xBB),
        ["PrimaryButtonIconBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["PrimaryButtonTextBrush"] = MediaColors.White,
        ["PrimaryButtonMutedTextBrush"] = MediaColor.FromRgb(0xD6, 0xEA, 0xFF),
        ["AdapterRowBrush"] = MediaColors.White,
        ["AdapterRowBorderBrush"] = MediaColor.FromRgb(0xD7, 0xE5, 0xF4),
        ["PillBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["FooterBrush"] = MediaColor.FromRgb(0xF1, 0xF5, 0xF9),
        ["FooterBorderBrush"] = MediaColor.FromRgb(0xDC, 0xE5, 0xEF),
        ["DebugHeaderBrush"] = MediaColor.FromRgb(0xF1, 0xF5, 0xF9),
        ["DebugRowBrush"] = MediaColors.White,
        ["DebugAltRowBrush"] = MediaColor.FromRgb(0xF7, 0xFA, 0xFD),
        ["DebugSelectedBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["DebugCellBorderBrush"] = MediaColor.FromRgb(0xDF, 0xE7, 0xF0),
        ["SmallActionBrush"] = MediaColor.FromRgb(0xE7, 0xF1, 0xFF),
        ["SmallActionHoverBrush"] = MediaColor.FromRgb(0xD6, 0xE8, 0xFF),
        ["SmallActionBorderBrush"] = MediaColor.FromRgb(0xC5, 0xD9, 0xF2),
        ["SecondaryHoverBrush"] = MediaColor.FromRgb(0xED, 0xF5, 0xFF),
        ["PermissionBorderBrush"] = MediaColor.FromRgb(0xC5, 0xD9, 0xF2),
        ["PermissionHoverBrush"] = MediaColor.FromRgb(0xED, 0xF5, 0xFF),
        ["InputBorderBrush"] = MediaColor.FromRgb(0xD4, 0xDE, 0xEA),
        ["InputHoverBorderBrush"] = MediaColor.FromRgb(0x91, 0xBD, 0xEA),
        ["InputDisabledBorderBrush"] = MediaColor.FromRgb(0xE0, 0xE6, 0xEF),
        ["OverlayBrush"] = MediaColor.FromArgb(0xCC, 0xF5, 0xF7, 0xFA)
    };

    public void Apply(AppTheme theme)
    {
        var colors = theme == AppTheme.Light ? LightColors : DarkColors;
        foreach (var (key, color) in colors)
        {
            ApplyBrush(key, color);
        }

        RefreshOpenWindows();
    }

    private static void ApplyBrush(string key, MediaColor color)
    {
        if (TryUpdateBrushRecursive(WpfApplication.Current.Resources, key, color))
        {
            return;
        }
    }

    private static bool TryUpdateBrushRecursive(ResourceDictionary dictionary, string key, MediaColor color)
    {
        if (TryUpdateBrush(dictionary, key, color))
        {
            return true;
        }

        foreach (var mergedDictionary in dictionary.MergedDictionaries)
        {
            if (TryUpdateBrushRecursive(mergedDictionary, key, color))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryUpdateBrush(ResourceDictionary dictionary, string key, MediaColor color)
    {
        if (!dictionary.Contains(key))
        {
            return false;
        }

        if (dictionary[key] is SolidColorBrush brush && !brush.IsFrozen)
        {
            brush.Color = color;
        }
        else
        {
            dictionary[key] = new SolidColorBrush(color);
        }

        return true;
    }

    private static void RefreshOpenWindows()
    {
        foreach (Window window in WpfApplication.Current.Windows)
        {
            // DynamicResource 会自动重新取 Brush；InvalidateVisual 用来处理已打开弹窗和 Popup 的即时重绘。
            window.InvalidateVisual();
        }
    }
}

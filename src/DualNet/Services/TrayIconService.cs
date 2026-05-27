using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DualNet.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;
    private readonly IntPtr _trayIconHandle;
    private readonly ContextMenuStrip _menu;
    private readonly Action _showWindow;
    private readonly Action _toggleConnection;
    private readonly Action _openDiagnostics;
    private readonly Action<string> _switchProfile;
    private readonly Action _exitApplication;
    private readonly Func<TrayMenuSnapshot> _createSnapshot;

    public TrayIconService(
        Action showWindow,
        Action toggleConnection,
        Action openDiagnostics,
        Action<string> switchProfile,
        Action exitApplication,
        Func<TrayMenuSnapshot> createSnapshot)
    {
        _showWindow = showWindow;
        _toggleConnection = toggleConnection;
        _openDiagnostics = openDiagnostics;
        _switchProfile = switchProfile;
        _exitApplication = exitApplication;
        _createSnapshot = createSnapshot;
        _menu = new ContextMenuStrip();
        _menu.Opening += (_, _) => RebuildMenu();
        RebuildMenu();

        (_trayIcon, _trayIconHandle) = CreateDualNetIcon();
        _notifyIcon = new NotifyIcon
        {
            Text = "DualNet",
            Icon = _trayIcon,
            ContextMenuStrip = _menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => _showWindow();
    }

    private void RebuildMenu()
    {
        var snapshot = _createSnapshot();
        _menu.Items.Clear();
        _menu.Items.Add(new ToolStripMenuItem(snapshot.StatusText) { Enabled = false });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("打开主页面", null, (_, _) => _showWindow());
        _menu.Items.Add(new ToolStripMenuItem(snapshot.ToggleText, null, (_, _) => _toggleConnection())
        {
            Enabled = snapshot.CanToggle
        });
        _menu.Items.Add("打开诊断日志", null, (_, _) => _openDiagnostics());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("最近方案") { Enabled = false });

        if (snapshot.RecentProfiles.Count == 0)
        {
            _menu.Items.Add(new ToolStripMenuItem("暂无方案") { Enabled = false });
        }
        else
        {
            foreach (var profile in snapshot.RecentProfiles)
            {
                var item = new ToolStripMenuItem(profile.DisplayName, null, (_, _) => _switchProfile(profile.Id))
                {
                    Checked = profile.IsCurrent,
                    Enabled = snapshot.CanSwitchProfiles && !profile.IsCurrent
                };
                _menu.Items.Add(item);
            }
        }

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("退出", null, (_, _) => _exitApplication());
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _trayIcon.Dispose();
        DestroyIcon(_trayIconHandle);
    }

    private static (Icon Icon, IntPtr Handle) CreateDualNetIcon()
    {
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var background = new LinearGradientBrush(
            new Rectangle(0, 0, 64, 64),
            Color.FromArgb(28, 76, 77),
            Color.FromArgb(16, 32, 48),
            45f);
        using var accent = new SolidBrush(Color.FromArgb(108, 242, 208));
        using var border = new Pen(Color.FromArgb(85, 108, 242, 208), 2);
        using var arrowPen = new Pen(Color.FromArgb(108, 242, 208), 4)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        using var rounded = CreateRoundedRectanglePath(new Rectangle(6, 6, 52, 52), 16);
        graphics.FillPath(background, rounded);
        graphics.DrawPath(border, rounded);

        using var font = new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel);
        graphics.DrawString("D", font, accent, new PointF(16, 15));

        // 两组短箭头暗示“内网/公网分流”，比单个字母更贴合 DualNet 的产品功能。
        graphics.DrawLine(arrowPen, 38, 22, 49, 22);
        graphics.DrawLine(arrowPen, 44, 17, 49, 22);
        graphics.DrawLine(arrowPen, 44, 27, 49, 22);
        graphics.DrawLine(arrowPen, 49, 42, 38, 42);
        graphics.DrawLine(arrowPen, 43, 37, 38, 42);
        graphics.DrawLine(arrowPen, 43, 47, 38, 42);

        var handle = bitmap.GetHicon();
        return (Icon.FromHandle(handle), handle);
    }

    private static GraphicsPath CreateRoundedRectanglePath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}

public sealed record TrayProfileMenuItem(string Id, string DisplayName, bool IsCurrent);

public sealed record TrayMenuSnapshot(
    string StatusText,
    string ToggleText,
    bool CanToggle,
    bool CanSwitchProfiles,
    IReadOnlyList<TrayProfileMenuItem> RecentProfiles);

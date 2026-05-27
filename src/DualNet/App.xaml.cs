using System.Windows;
using System.Diagnostics;
using DualNet.Services;
using DualNet.ViewModels;
using DualNet.Views;

namespace DualNet;

public partial class App : System.Windows.Application
{
    private const string InstanceMutexName = "DualNet.SingleInstance.Mutex";
    private const string ShowWindowEventName = "DualNet.ShowMainWindow.Event";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _showWindowEvent;
    private Thread? _showWindowListener;
    private TrayIconService? _trayIconService;
    private MainWindow? _mainWindow;
    private bool _isExitRequested;
    private bool _ownsInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        var originalProcessId = GetElevatedRestartSourceProcessId(e.Args);
        _instanceMutex = AcquireInstanceMutex(originalProcessId, out var isFirstInstance);
        if (!isFirstInstance)
        {
            // 第二个普通进程只负责唤醒已运行窗口，避免同时修改网卡或路由。
            if (EventWaitHandle.TryOpenExisting(ShowWindowEventName, out var showEvent))
            {
                using (showEvent)
                {
                    showEvent.Set();
                }
            }

            Environment.Exit(0);
            return;
        }

        _ownsInstanceMutex = true;
        base.OnStartup(e);
        SyncStartupSetting();

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        StartSingleInstanceListener();

        _mainWindow = new MainWindow();
        _mainWindow.Closing += (_, args) =>
        {
            if (_isExitRequested)
            {
                return;
            }

            args.Cancel = true;
            _mainWindow.Hide();
        };

        _trayIconService = new TrayIconService(
            showWindow: ShowMainWindow,
            toggleConnection: ToggleConnectionFromTray,
            openDiagnostics: OpenDiagnosticsFromTray,
            switchProfile: SwitchProfileFromTray,
            createSnapshot: CreateTrayMenuSnapshot,
            exitApplication: ExitApplication);

        ShowMainWindow();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIconService?.Dispose();
        _showWindowEvent?.Dispose();
        if (_ownsInstanceMutex)
        {
            _instanceMutex?.ReleaseMutex();
        }

        _instanceMutex?.Dispose();
        base.OnExit(e);
    }

    private void StartSingleInstanceListener()
    {
        _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
        _showWindowListener = new Thread(() =>
        {
            while (_showWindowEvent.WaitOne())
            {
                try
                {
                    Dispatcher.BeginInvoke(ShowMainWindow);
                }
                catch
                {
                    break;
                }
            }
        })
        {
            IsBackground = true,
            Name = "DualNet single-instance listener"
        };
        _showWindowListener.Start();
    }

    private static void SyncStartupSetting()
    {
        try
        {
            var settings = new AppSettingsStore().Load();
            _ = new StartupService().SyncFromSettings(settings.StartWithWindows);
        }
        catch
        {
            // 启动项同步失败不应阻断主程序启动；用户可在系统配置中重新保存。
        }
    }

    private void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
        _mainWindow.Topmost = true;
        _mainWindow.Topmost = false;
        _mainWindow.Focus();
    }

    private TrayMenuSnapshot CreateTrayMenuSnapshot()
    {
        if (!Dispatcher.CheckAccess())
        {
            return Dispatcher.Invoke(CreateTrayMenuSnapshot);
        }

        if (_mainWindow?.DataContext is not MainViewModel viewModel)
        {
            return new TrayMenuSnapshot("DualNet：未初始化", "启用 DualNet", false, false, []);
        }

        return new TrayMenuSnapshot(
            viewModel.TrayStatusText,
            viewModel.IsDualModeEnabled ? "关闭 DualNet" : "启用 DualNet",
            !viewModel.IsOperationBusy,
            viewModel.CanSwitchProfileFromTray,
            viewModel.GetTrayRecentProfiles());
    }

    private void ToggleConnectionFromTray()
    {
        Dispatcher.BeginInvoke(() =>
        {
            ShowMainWindow();
            if (_mainWindow?.DataContext is MainViewModel viewModel)
            {
                viewModel.RequestToggleDualMode();
            }
        });
    }

    private void OpenDiagnosticsFromTray()
    {
        Dispatcher.BeginInvoke(() =>
        {
            ShowMainWindow();
            var window = new DebugLogWindow
            {
                Owner = _mainWindow
            };
            window.ShowDialog();
        });
    }

    private void SwitchProfileFromTray(string profileId)
    {
        Dispatcher.BeginInvoke(() =>
        {
            ShowMainWindow();
            if (_mainWindow?.DataContext is MainViewModel viewModel)
            {
                viewModel.SwitchCurrentProfileFromTray(profileId);
            }
        });
    }

    private void ExitApplication()
    {
        _ = ExitApplicationAsync();
    }

    private async Task ExitApplicationAsync()
    {
        if (_mainWindow?.DataContext is MainViewModel viewModel)
        {
            ShowMainWindow();
            var canExit = await viewModel.PrepareForApplicationExitAsync();
            if (!canExit)
            {
                ShowMainWindow();
                return;
            }
        }

        _isExitRequested = true;
        _trayIconService?.Dispose();
        Shutdown();
    }

    private Mutex AcquireInstanceMutex(int? originalProcessId, out bool isFirstInstance)
    {
        var mutex = new Mutex(true, InstanceMutexName, out isFirstInstance);
        if (isFirstInstance || originalProcessId is null)
        {
            return mutex;
        }

        mutex.Dispose();
        WaitForOriginalProcessExit(originalProcessId.Value);
        return new Mutex(true, InstanceMutexName, out isFirstInstance);
    }

    private static int? GetElevatedRestartSourceProcessId(IEnumerable<string> args)
    {
        const string prefix = "--elevated-restart=";
        var value = args.FirstOrDefault(arg => arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return int.TryParse(value?[prefix.Length..], out var processId) ? processId : null;
    }

    private static void WaitForOriginalProcessExit(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            process.WaitForExit(8000);
        }
        catch
        {
            // 原进程可能已经退出；这里静默继续，让管理员进程继续尝试抢占单实例锁。
        }
    }
}

using System.IO;
using System.Threading;
using System.Windows;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
using AetherNotch.App.Tools;
using AetherNotch.App.UI;
using AetherNotch.App.Widgets;

namespace AetherNotch.App;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private TrayIconService? _trayIcon;

    public AppConfig Config { get; private set; } = new();
    public ThemeManager ThemeManager { get; } = new();
    public WindowStateMonitor WindowMonitor { get; } = new();
    public MediaService MediaService { get; } = new();
    public AudioMixerService AudioMixer { get; } = new();
    public SystemTelemetryService Telemetry { get; } = new();
    public WasapiLoopbackService WasapiLoopback { get; } = new();
    public SystemServices SystemServices { get; } = new();
    public PluginHost PluginHost { get; } = new();
    public VoiceMemoService VoiceMemo { get; } = new();
    public WidgetManager WidgetManager { get; private set; } = null!;

    public ControlCenterWindow? ControlCenter { get; private set; }
    public NotchWindow? NotchWindow { get; private set; }
    public TaskbarWindow? TaskbarWindow { get; private set; }
    public LauncherWindow? LauncherWindow { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            LogError("DispatcherUnhandledException", args.Exception);
            args.Handled = true;
        };

        try
        {
            _singleInstanceMutex = new Mutex(true, @"Local\AetherNotch_SingleInstance", out bool isNew);
            if (!isNew) { Shutdown(); return; }

            Config = AppConfig.Load();
            ThemeManager.ApplyFromConfig(Config);
            try { AudioMixer.Initialize(); } catch (Exception ex) { LogError("AudioMixer", ex); }
            try { WasapiLoopback.Start(); } catch (Exception ex) { LogError("WasapiLoopback", ex); }

            WidgetManager = new WidgetManager(this);
            NotchWindow = new NotchWindow(this);
            TaskbarWindow = new TaskbarWindow(this);
            LauncherWindow = new LauncherWindow(this);
            ControlCenter = new ControlCenterWindow(this);

            _trayIcon = new TrayIconService(
                onOpenControlCenter: ShowControlCenter,
                onToggleIsland: () => { Config.EnableDynamicIsland = !Config.EnableDynamicIsland; Config.Save(); ApplyModuleVisibility(); },
                onExit: () => { ControlCenter?.ForceClose(); Shutdown(); });

            SyncTaskbarFromConfig();
            ApplyModuleVisibility();
            WidgetManager.RestoreFromConfig();

            ControlCenter.Show();

            try { PluginHost.LoadAllFromDefaultDirectory(); } catch (Exception ex) { LogError("PluginHost", ex); }
            try { await MediaService.InitializeAsync(); } catch (Exception ex) { LogError("MediaService", ex); }
        }
        catch (Exception ex)
        {
            LogError("OnStartup", ex);
            MessageBox.Show($"AetherNotch failed to start:\n\n{ex.Message}\n\n{ex.StackTrace}", "AetherNotch Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    public void ShowControlCenter()
    {
        if (ControlCenter == null) return;
        if (!ControlCenter.IsVisible) ControlCenter.Show();
        ControlCenter.WindowState = WindowState.Normal;
        ControlCenter.Activate();
    }

    public void ApplyModuleVisibility()
    {
        if (NotchWindow != null)
        {
            if (Config.EnableDynamicIsland) NotchWindow.Show();
            else NotchWindow.Hide();
        }
        if (TaskbarWindow != null)
        {
            if (Config.EnableCustomTaskbar) { SyncTaskbarFromConfig(); TaskbarWindow.Show(); }
            else { TaskbarWindow.RestoreNativeTaskbar(); TaskbarWindow.Hide(); }
        }
    }

    public void SyncTaskbarFromConfig()
    {
        if (TaskbarWindow == null) return;
        TaskbarWindow.Config.Style = Config.TaskbarStyle switch { "islands" => TaskbarStyle.Islands, "full" => TaskbarStyle.Full, _ => TaskbarStyle.Dock };
        TaskbarWindow.Config.Edge = Config.TaskbarEdge == "top" ? TaskbarEdge.Top : TaskbarEdge.Bottom;
        TaskbarWindow.Config.BarHeight = Config.TaskbarHeight;
        TaskbarWindow.Config.CornerRadius = Config.TaskbarCornerRadius;
        TaskbarWindow.Config.OpacityPercent = Config.TaskbarOpacity;
        TaskbarWindow.Config.HideNativeTaskbar = Config.EnableCustomTaskbar && Config.HideNativeTaskbar;
        TaskbarWindow.Config.IconsOnly = Config.TaskbarIconsOnly;
        TaskbarWindow.Config.AutoHide = Config.TaskbarAutoHide;
        TaskbarWindow.ApplyConfig();
    }

    public void ToggleLauncher()
    {
        if (!Config.EnableLauncher || LauncherWindow == null) return;
        if (LauncherWindow.IsVisible) LauncherWindow.Hide();
        else LauncherWindow.ShowCentered();
    }

    public static void LogError(string context, Exception ex)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "startup.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}: {ex}{Environment.NewLine}");
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        WidgetManager?.Dispose();
        TaskbarWindow?.RestoreNativeTaskbar();
        VoiceMemo.StopIfRecording();
        PluginHost.Dispose();
        WasapiLoopback.Dispose();
        AudioMixer.Dispose();
        SystemServices.SetCoffeeMode(false);
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}

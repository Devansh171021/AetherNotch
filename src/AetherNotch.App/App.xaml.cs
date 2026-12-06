using System.IO;
using System.Threading;
using System.Windows;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
using AetherNotch.App.Tools;
using AetherNotch.App.UI;

namespace AetherNotch.App;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    public ThemeManager ThemeManager { get; } = new();
    public WindowStateMonitor WindowMonitor { get; } = new();
    public MediaService MediaService { get; } = new();
    public AudioMixerService AudioMixer { get; } = new();
    public SystemServices SystemServices { get; } = new();
    public PluginHost PluginHost { get; } = new();
    public VoiceMemoService VoiceMemo { get; } = new();

    public NotchWindow? NotchWindow { get; private set; }
    public TaskbarWindow? TaskbarWindow { get; private set; }
    public LauncherWindow? LauncherWindow { get; private set; }
    public DesktopWidgetWindow? DesktopWidget { get; private set; }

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
            if (!isNew)
            {
                Shutdown();
                return;
            }

            try { ThemeManager.ApplyWallpaperAccent(); } catch (Exception ex) { LogError("WallpaperAccent", ex); }
            try { AudioMixer.Initialize(); } catch (Exception ex) { LogError("AudioMixer", ex); }

            NotchWindow = new NotchWindow(this);
            NotchWindow.Show();

            TaskbarWindow = new TaskbarWindow(this);
            LauncherWindow = new LauncherWindow(this);
            DesktopWidget = new DesktopWidgetWindow(this);

            try { PluginHost.LoadAllFromDefaultDirectory(); } catch (Exception ex) { LogError("PluginHost", ex); }
            try { await MediaService.InitializeAsync(); } catch (Exception ex) { LogError("MediaService", ex); }
        }
        catch (Exception ex)
        {
            LogError("OnStartup", ex);
            MessageBox.Show(
                $"AetherNotch failed to start:\n\n{ex.Message}\n\nLog: %LOCALAPPDATA%\\AetherNotch\\startup.log",
                "AetherNotch Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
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

    public void ToggleLauncher()
    {
        if (LauncherWindow == null) return;
        if (LauncherWindow.IsVisible) LauncherWindow.Hide();
        else LauncherWindow.ShowCentered();
    }

    public void ToggleCustomTaskbar(bool enable)
    {
        if (TaskbarWindow == null) return;
        if (enable) { TaskbarWindow.ApplyConfig(); TaskbarWindow.Show(); }
        else { TaskbarWindow.RestoreNativeTaskbar(); TaskbarWindow.Hide(); }
    }

    public void ToggleDesktopWidgets(bool enable)
    {
        if (DesktopWidget == null) return;
        if (enable) { DesktopWidget.Show(); DesktopWidgetHost.PinToDesktopLayer(DesktopWidget); }
        else DesktopWidget.Hide();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        TaskbarWindow?.RestoreNativeTaskbar();
        VoiceMemo.StopIfRecording();
        PluginHost.Dispose();
        AudioMixer.Dispose();
        SystemServices.SetCoffeeMode(false);
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}

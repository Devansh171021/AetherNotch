using System.IO;
using System.Threading;
using System.Windows;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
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

    private NotchWindow? _notchWindow;
    private TaskbarWindow? _taskbarWindow;
    private LauncherWindow? _launcherWindow;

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

            // Show the Notch window immediately so startup is never blocked by WinRT/audio init
            _notchWindow = new NotchWindow(this);
            _notchWindow.Show();

            _taskbarWindow = new TaskbarWindow(this);
            _launcherWindow = new LauncherWindow(this);

            try { AudioMixer.Initialize(); } catch (Exception ex) { LogError("AudioMixer", ex); }
            try { PluginHost.LoadAllFromDefaultDirectory(); } catch (Exception ex) { LogError("PluginHost", ex); }
            try { await MediaService.InitializeAsync(); } catch (Exception ex) { LogError("MediaService", ex); }
        }
        catch (Exception ex)
        {
            LogError("OnStartup", ex);
            MessageBox.Show(
                $"AetherNotch failed to start:\n\n{ex.Message}\n\nDetails saved to %LOCALAPPDATA%\\AetherNotch\\startup.log",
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
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AetherNotch");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "startup.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}: {ex}{Environment.NewLine}");
        }
        catch { }
    }

    public void ToggleLauncher()
    {
        if (_launcherWindow == null) return;
        if (_launcherWindow.IsVisible) _launcherWindow.Hide();
        else _launcherWindow.ShowCentered();
    }

    public void ToggleCustomTaskbar(bool enable)
    {
        if (_taskbarWindow == null) return;
        if (enable) _taskbarWindow.Show();
        else _taskbarWindow.Hide();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        PluginHost.Dispose();
        AudioMixer.Dispose();
        SystemServices.SetCoffeeMode(false);
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}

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

        _singleInstanceMutex = new Mutex(true, @"Local\AetherNotch_SingleInstance", out bool isNew);
        if (!isNew)
        {
            Shutdown();
            return;
        }

        // Apply wallpaper-adaptive accent color on launch
        ThemeManager.ApplyWallpaperAccent();

        await MediaService.InitializeAsync();
        AudioMixer.Initialize();
        PluginHost.LoadAllFromDefaultDirectory();

        _notchWindow = new NotchWindow(this);
        _notchWindow.Show();

        // Optional replacement taskbar (enabled via settings)
        _taskbarWindow = new TaskbarWindow(this);
        _launcherWindow = new LauncherWindow(this);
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

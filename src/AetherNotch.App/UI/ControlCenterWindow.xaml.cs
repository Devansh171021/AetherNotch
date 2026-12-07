using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
using AetherNotch.App.Widgets;

namespace AetherNotch.App.UI;

public partial class ControlCenterWindow : Window
{
    private const int WM_NCLBUTTONDOWN = 0x00A1;
    private static readonly IntPtr HTCAPTION = new(2);
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private readonly App _app;
    private bool _allowClose;
    private bool _ready;
    private List<RegistryPluginEntry> _registryCache = new();

    public ControlCenterWindow(App app)
    {
        _app = app;
        InitializeComponent();

        Loaded += async (_, _) =>
        {
            GlassBackdrop.ApplyWindows11Acrylic(this, darkMode: true, useMica: true);
            await InitWebViewAsync();
        };

        Closing += (_, e) =>
        {
            if (!_allowClose) { e.Cancel = true; Hide(); }
        };
    }

    public void ForceClose() { _allowClose = true; Close(); }

    private async Task InitWebViewAsync()
    {
        try
        {
            var env = await App.GetSharedWebView2EnvironmentAsync();
            await Web.EnsureCoreWebView2Async(env);
            Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            Web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            Web.CoreWebView2.WebMessageReceived += OnWebMessage;
            string uiDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "ui");
            Directory.CreateDirectory(uiDir);
            string htmlPath = Path.Combine(uiDir, "settings.html");
            File.WriteAllText(htmlPath, ControlCenterHtml.Content);
            Web.Source = new Uri(htmlPath);
            _registryCache = await _app.PluginHost.FetchGitHubRegistryAsync();
            PushStateToUi();
        }
        catch (Exception ex) { App.LogError("ControlCenterWebView", ex); }
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            var root = doc.RootElement;
            string cmd = root.GetProperty("cmd").GetString() ?? "";

            switch (cmd)
            {
                case "ready":
                    _ready = true;
                    PushStateToUi();
                    break;
                case "winDrag":
                    IntPtr hwnd = new WindowInteropHelper(this).Handle;
                    if (hwnd != IntPtr.Zero) { ReleaseCapture(); SendMessage(hwnd, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero); }
                    break;
                case "winMin":
                    WindowState = WindowState.Minimized;
                    break;
                case "winMax":
                    WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                    break;
                case "winClose":
                    Hide();
                    break;
                case "quit":
                    ForceClose();
                    Application.Current.Shutdown();
                    break;
                case "toggleModule":
                    string mid = root.GetProperty("id").GetString() ?? "";
                    if (!string.IsNullOrEmpty(mid))
                    {
                        if (_app.Config.EnabledModules.Contains(mid))
                        {
                            if (_app.Config.EnabledModules.Count > 1) _app.Config.EnabledModules.Remove(mid);
                        }
                        else _app.Config.EnabledModules.Add(mid);
                        _app.Config.Save();
                        _app.NotchWindow?.ApplyLiveConfig();
                        PushStateToUi();
                    }
                    break;
                case "toggleWidget":
                    _app.WidgetManager.ToggleWidget(root.GetProperty("id").GetString() ?? "");
                    PushStateToUi();
                    break;
                case "installPlugin":
                    string pid = root.GetProperty("id").GetString() ?? "";
                    var entry = _registryCache.FirstOrDefault(x => x.Id == pid);
                    if (entry != null) await _app.PluginHost.InstallFromRegistryAsync(entry);
                    PushStateToUi();
                    break;
                case "refreshPlugins":
                    _registryCache = await _app.PluginHost.FetchGitHubRegistryAsync();
                    PushStateToUi();
                    break;
                case "openWidgetsFolder":
                    Directory.CreateDirectory(WidgetCatalog.WidgetsDir);
                    Process.Start(new ProcessStartInfo(WidgetCatalog.WidgetsDir) { UseShellExecute = true });
                    break;
                case "openPluginsFolder":
                    Directory.CreateDirectory(PluginHost.PluginsDir);
                    Process.Start(new ProcessStartInfo(PluginHost.PluginsDir) { UseShellExecute = true });
                    break;
                case "openGithub":
                    Process.Start(new ProcessStartInfo("https://github.com/Devansh171021/AetherNotch") { UseShellExecute = true });
                    break;
                case "setOpt":
                    ApplyOption(root.GetProperty("key").GetString() ?? "", root.GetProperty("val"));
                    PushStateToUi();
                    break;
            }
        }
        catch (Exception ex) { App.LogError("ControlCenterMsg", ex); }
    }

    private void ApplyOption(string key, JsonElement val)
    {
        var c = _app.Config;
        bool refreshTheme = false;
        bool refreshNotch = false;
        bool refreshTaskbar = false;

        switch (key)
        {
            case "EnableDynamicIsland": c.EnableDynamicIsland = val.GetBoolean(); _app.ApplyModuleVisibility(); break;
            case "EnableCustomTaskbar": c.EnableCustomTaskbar = val.GetBoolean(); _app.ApplyModuleVisibility(); break;
            case "EnableLauncher": c.EnableLauncher = val.GetBoolean(); break;
            case "LaunchAtStartup": c.LaunchAtStartup = val.GetBoolean(); c.ApplyStartupRegistry(); break;

            // General
            case "TimeFormat": c.TimeFormat = val.GetString() ?? "system"; refreshNotch = true; break;
            case "TempUnit": c.TempUnit = val.GetString() ?? "c"; refreshNotch = true; break;
            case "WindUnit": c.WindUnit = val.GetString() ?? "kmh"; refreshNotch = true; break;
            case "HoverOpenDelayMs": c.HoverOpenDelayMs = val.GetInt32(); break;
            case "CloseDelayMs": c.CloseDelayMs = val.GetInt32(); break;

            // Notch
            case "VisibilityMode": c.VisibilityMode = val.GetString() ?? "smart"; refreshNotch = true; break;
            case "MaximizedBehavior": c.MaximizedBehavior = val.GetString() ?? "mini"; refreshNotch = true; break;
            case "NotchStyle": c.NotchStyle = val.GetString() ?? "notch"; refreshNotch = true; break;
            case "NotchShape": c.NotchShape = val.GetString() ?? "default"; refreshNotch = true; break;
            case "NotchSizePercent": c.NotchSizePercent = val.GetInt32(); refreshNotch = true; break;
            case "RestingLayout": c.RestingLayout = val.GetString() ?? "corners"; refreshNotch = true; break;
            case "OpensOn": c.OpensOn = val.GetString() ?? "hover"; break;
            case "HideOnFullscreen": c.HideOnFullscreen = val.GetBoolean(); refreshNotch = true; break;
            case "ShowEventsOverApps": c.ShowEventsOverApps = val.GetBoolean(); break;
            case "TabAnimations": c.TabAnimations = val.GetBoolean(); refreshNotch = true; break;
            case "ScrollSwitchesTabs": c.ScrollSwitchesTabs = val.GetBoolean(); break;

            // Pet & Eyes
            case "EnableCatPet": c.EnableCatPet = val.GetBoolean(); refreshNotch = true; break;
            case "EnableEyes": c.EnableEyes = val.GetBoolean(); refreshNotch = true; break;
            case "EyesStyle": c.EyesStyle = val.GetString() ?? "amber"; refreshNotch = true; break;

            // Closed state
            case "ShowClosedTime": c.ShowClosedTime = val.GetBoolean(); refreshNotch = true; break;
            case "ClockStyle": c.ClockStyle = val.GetString() ?? "digital"; refreshNotch = true; break;
            case "ShowClosedDate": c.ShowClosedDate = val.GetBoolean(); refreshNotch = true; break;
            case "ShowClosedBattery": c.ShowClosedBattery = val.GetBoolean(); refreshNotch = true; break;
            case "ShowClosedNowPlaying": c.ShowClosedNowPlaying = val.GetBoolean(); refreshNotch = true; break;
            case "ShowClosedPrivacy": c.ShowClosedPrivacy = val.GetBoolean(); refreshNotch = true; break;

            // Edge Light
            case "EdgeLightEnabled": c.EdgeLightEnabled = val.GetBoolean(); refreshNotch = true; break;
            case "EdgeLightStyle": c.EdgeLightStyle = val.GetString() ?? "comet"; refreshNotch = true; break;
            case "EdgeLightColor": c.EdgeLightColor = val.GetString() ?? "#f27a2e"; refreshNotch = true; break;
            case "EdgeLightIntensity": c.EdgeLightIntensity = val.GetInt32(); refreshNotch = true; break;
            case "EdgeLightSpeed": c.EdgeLightSpeed = val.GetString() ?? "normal"; refreshNotch = true; break;
            case "EdgeLightWhen": c.EdgeLightWhen = val.GetString() ?? "events"; refreshNotch = true; break;

            // Appearance
            case "ThemePreset": c.ThemePreset = val.GetString() ?? "ember"; refreshTheme = true; refreshNotch = true; refreshTaskbar = true; break;
            case "ClosedOpacity": c.ClosedOpacity = val.GetInt32(); refreshTheme = true; refreshNotch = true; break;
            case "OutlineEnabled": c.OutlineEnabled = val.GetBoolean(); refreshNotch = true; break;
            case "OutlineWidth": c.OutlineWidth = val.GetInt32(); refreshNotch = true; break;
            case "TintOutlineFromWallpaper": c.TintOutlineFromWallpaper = val.GetBoolean(); refreshTheme = true; refreshNotch = true; break;
            case "ShadowDepth": c.ShadowDepth = val.GetString() ?? "medium"; refreshNotch = true; break;
            case "SoftEdge": c.SoftEdge = val.GetString() ?? "medium"; refreshNotch = true; break;

            // Taskbar & Widgets
            case "WidgetsLocked": _app.WidgetManager.SetAllLocked(val.GetBoolean()); break;
            case "TaskbarVisibility": c.TaskbarVisibility = val.GetString() ?? "smart"; refreshTaskbar = true; break;
            case "TaskbarIconsOnly": c.TaskbarIconsOnly = val.GetBoolean(); refreshTaskbar = true; break;
            case "TaskbarHoverEffect": c.TaskbarHoverEffect = val.GetString() ?? "magnify"; refreshTaskbar = true; break;
            case "TaskbarEdge": c.TaskbarEdge = val.GetString() ?? "bottom"; refreshTaskbar = true; break;
            case "TaskbarIconSize": c.TaskbarIconSize = val.GetInt32(); refreshTaskbar = true; break;
            case "TaskbarCornerRadius": c.TaskbarCornerRadius = val.GetInt32(); refreshTaskbar = true; break;
            case "TaskbarOpacity": c.TaskbarOpacity = val.GetInt32(); refreshTaskbar = true; break;
            case "HideNativeTaskbar": c.HideNativeTaskbar = val.GetBoolean(); refreshTaskbar = true; break;
        }

        c.Save();
        if (refreshTheme) _app.ThemeManager.ApplyFromConfig(c);
        if (refreshNotch) _app.NotchWindow?.ApplyLiveConfig();
        if (refreshTaskbar) _app.SyncTaskbarFromConfig();
    }

    private void PushStateToUi()
    {
        if (!_ready || Web.CoreWebView2 == null) return;
        var payload = new
        {
            accentHex = _app.ThemeManager.AccentHex,
            config = _app.Config,
            widgets = WidgetCatalog.BuiltIn.Select(w => new
            {
                id = w.Id, name = w.Name, category = w.Category, description = w.Description,
                active = _app.WidgetManager.IsWidgetActive(w.Id)
            }),
            plugins = _registryCache.Select(p => new
            {
                id = p.Id, name = p.Name, author = p.Author, version = p.Version, category = p.Category,
                perms = p.Permissions.Count > 0 ? string.Join(", ", p.Permissions) : "none",
                installed = _app.PluginHost.LoadedPlugins.Any(x => x.Id == p.Id)
            })
        };
        string json = JsonSerializer.Serialize(payload);
        _ = Web.CoreWebView2.ExecuteScriptAsync($"window.hydrateState && window.hydrateState({json});");
    }
}

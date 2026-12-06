using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
using AetherNotch.App.Widgets;

namespace AetherNotch.App.UI;

public partial class ControlCenterWindow : Window
{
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
            string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Web.EnsureCoreWebView2Async(env);
            Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            Web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            Web.CoreWebView2.WebMessageReceived += OnWebMessage;
            Web.NavigateToString(ControlCenterHtml.Content);
            _registryCache = await _app.PluginHost.FetchGitHubRegistryAsync();
        }
        catch (Exception ex)
        {
            App.LogError("ControlCenterWebView", ex);
        }
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            string raw = e.TryGetWebMessageAsString();
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            string cmd = root.GetProperty("cmd").GetString() ?? "";

            switch (cmd)
            {
                case "ready":
                    _ready = true;
                    PushStateToUi();
                    break;
                case "quit":
                    ForceClose();
                    Application.Current.Shutdown();
                    break;
                case "wallpaperAccent":
                    _app.Config.UseWallpaperAccent = true;
                    _app.Config.Save();
                    _app.ThemeManager.ApplyWallpaperAccent();
                    PushStateToUi();
                    break;
                case "setTheme":
                    string tk = root.GetProperty("key").GetString() ?? "obsidian";
                    _app.Config.ThemePreset = tk;
                    _app.Config.UseWallpaperAccent = false;
                    _app.Config.Save();
                    _app.ThemeManager.ApplyPreset(tk);
                    PushStateToUi();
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
        switch (key)
        {
            case "EnableDynamicIsland": c.EnableDynamicIsland = val.GetBoolean(); _app.ApplyModuleVisibility(); break;
            case "EnableCustomTaskbar": c.EnableCustomTaskbar = val.GetBoolean(); _app.ApplyModuleVisibility(); break;
            case "EnableLauncher": c.EnableLauncher = val.GetBoolean(); break;
            case "ShrinkOnMaximized": c.ShrinkOnMaximized = val.GetBoolean(); break;
            case "ExpandOnDesktop": c.ExpandOnDesktop = val.GetBoolean(); break;
            case "HideOnFullscreen": c.HideOnFullscreen = val.GetBoolean(); break;
            case "CompactNotchShape": c.CompactNotchShape = val.GetString() ?? "macos"; break;
            case "MotionStyle": c.MotionStyle = val.GetString() ?? "spring"; break;
            case "LaunchAtStartup": c.LaunchAtStartup = val.GetBoolean(); c.ApplyStartupRegistry(); break;
            case "WidgetsLocked": _app.WidgetManager.SetAllLocked(val.GetBoolean()); break;
            case "TaskbarStyle": c.TaskbarStyle = val.GetString() ?? "islands"; _app.SyncTaskbarFromConfig(); break;
            case "TaskbarEdge": c.TaskbarEdge = val.GetString() ?? "bottom"; _app.SyncTaskbarFromConfig(); break;
            case "TaskbarHeight": c.TaskbarHeight = val.GetDouble(); _app.SyncTaskbarFromConfig(); break;
            case "TaskbarCornerRadius": c.TaskbarCornerRadius = val.GetDouble(); _app.SyncTaskbarFromConfig(); break;
            case "TaskbarOpacity": c.TaskbarOpacity = val.GetDouble(); _app.SyncTaskbarFromConfig(); break;
            case "HideNativeTaskbar": c.HideNativeTaskbar = val.GetBoolean(); _app.SyncTaskbarFromConfig(); break;
        }
        c.Save();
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

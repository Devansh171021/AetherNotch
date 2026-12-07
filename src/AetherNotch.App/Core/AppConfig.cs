using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace AetherNotch.App.Core;

public sealed class WidgetPlacement
{
    public string Id { get; set; } = "";
    public double Left { get; set; } = 60;
    public double Top { get; set; } = 90;
    public double Width { get; set; } = 260;
    public double Height { get; set; } = 160;
}

public sealed class AppConfig
{
    // Core Modules
    public bool EnableDynamicIsland { get; set; } = true;
    public bool EnableCustomTaskbar { get; set; } = false;
    public bool EnableLauncher { get; set; } = true;
    public bool WidgetsLocked { get; set; } = false;
    public bool LaunchAtStartup { get; set; } = false;

    // General
    public string TimeFormat { get; set; } = "system"; // system | 12h | 24h
    public string TempUnit { get; set; } = "c"; // c | f
    public string WindUnit { get; set; } = "kmh"; // kmh | mph
    public int HoverOpenDelayMs { get; set; } = 90;
    public int CloseDelayMs { get; set; } = 240;

    // Notch Visibility, Style & Behavior (Vayr-grade)
    public string VisibilityMode { get; set; } = "smart"; // always | smart | minimal | hidden
    public string MaximizedBehavior { get; set; } = "mini"; // arrow | mini
    public string NotchStyle { get; set; } = "notch"; // line | notch | island
    public string NotchShape { get; set; } = "default"; // default | compact | wide | circular | minimal | dynamic
    public int NotchSizePercent { get; set; } = 100; // 75..130
    public string RestingLayout { get; set; } = "corners"; // corners | center
    public string OpensOn { get; set; } = "hover"; // hover | click
    public bool HideOnFullscreen { get; set; } = true;
    public bool ShowEventsOverApps { get; set; } = true;
    public bool TabAnimations { get; set; } = true;
    public bool ScrollSwitchesTabs { get; set; } = true;

    // Cozy Cat Pet & Animated Eyes
    public bool EnableCatPet { get; set; } = true;
    public bool EnableEyes { get; set; } = false;
    public string EyesStyle { get; set; } = "amber"; // amber | classic | bubble | jade

    // When Closed, Show
    public bool ShowClosedTime { get; set; } = true;
    public string ClockStyle { get; set; } = "digital"; // digital | analog
    public bool ShowClosedDate { get; set; } = false;
    public bool ShowClosedBattery { get; set; } = true;
    public bool ShowClosedNowPlaying { get; set; } = true;
    public bool ShowClosedPrivacy { get; set; } = true;

    // Edge Light
    public bool EdgeLightEnabled { get; set; } = true;
    public string EdgeLightStyle { get; set; } = "comet"; // comet | twin | breathe
    public string EdgeLightColor { get; set; } = "#f27a2e";
    public int EdgeLightIntensity { get; set; } = 80; // 20..100
    public string EdgeLightSpeed { get; set; } = "normal"; // slow | normal | fast
    public string EdgeLightWhen { get; set; } = "events"; // always | events

    // Appearance & Surface
    public string ThemePreset { get; set; } = "ember"; // pureblack | ember | vivid | silver
    public int ClosedOpacity { get; set; } = 96; // 50..100
    public bool OutlineEnabled { get; set; } = true;
    public int OutlineWidth { get; set; } = 1; // 1 | 2 | 3
    public bool TintOutlineFromWallpaper { get; set; } = false;
    public string ShadowDepth { get; set; } = "medium"; // none | subtle | medium | deep
    public string SoftEdge { get; set; } = "medium"; // none | low | medium | high

    // Island Bottom Dock Modules (order & visibility)
    public List<string> EnabledModules { get; set; } = new()
    {
        "home", "system", "media", "timers", "clipboard", "files", "weather", "units", "notes", "plugins"
    };

    // Obsidian Glass Dock Taskbar
    public string TaskbarVisibility { get; set; } = "smart"; // smart | autohide | always
    public bool TaskbarIconsOnly { get; set; } = true;
    public string TaskbarHoverEffect { get; set; } = "magnify"; // magnify | subtle | off
    public string TaskbarEdge { get; set; } = "bottom"; // bottom | top
    public int TaskbarIconSize { get; set; } = 36; // 28..48
    public int TaskbarCornerRadius { get; set; } = 18; // 8..28
    public int TaskbarOpacity { get; set; } = 94; // 50..100
    public bool HideNativeTaskbar { get; set; } = false;
    public List<string> PinnedAppPaths { get; set; } = new();

    public List<WidgetPlacement> ActiveWidgets { get; set; } = new();

    private static string ConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AetherNotch", "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath));
                if (cfg != null)
                {
                    if (cfg.EnabledModules == null || cfg.EnabledModules.Count == 0)
                        cfg.EnabledModules = new() { "home", "system", "media", "timers", "clipboard", "files", "weather", "units", "notes", "plugins" };
                    cfg.PinnedAppPaths ??= new();
                    cfg.ActiveWidgets ??= new();
                    return cfg;
                }
            }
        }
        catch { }
        return new AppConfig();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    public void ApplyStartupRegistry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;
            if (LaunchAtStartup)
            {
                string? exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe)) key.SetValue("AetherNotch", $"\"{exe}\"");
            }
            else
            {
                key.DeleteValue("AetherNotch", false);
            }
        }
        catch { }
    }
}

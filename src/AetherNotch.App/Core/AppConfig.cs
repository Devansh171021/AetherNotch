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

    // General Behavior (Fenn-parity)
    public bool HoverToOpen { get; set; } = true;
    public int HoverOpenDelayMs { get; set; } = 100;
    public bool AutoCloseOnLeave { get; set; } = true;
    public int CloseDelayMs { get; set; } = 260;
    public bool ShrinkOnMaximized { get; set; } = true;
    public bool ExpandOnDesktop { get; set; } = true;
    public bool HideOnFullscreen { get; set; } = true;
    public bool ScrollSwitchesTabs { get; set; } = true;
    public bool ShowSystemHud { get; set; } = true;
    public bool ShowPrivacyDots { get; set; } = true;
    public string TargetMonitor { get; set; } = "primary"; // primary | cursor

    // Appearance (Fenn-parity)
    public string CompactNotchShape { get; set; } = "macos"; // macos | slim | trapezoid | mini
    public string ThemePreset { get; set; } = "cozycat";
    public bool UseWallpaperAccent { get; set; } = false;
    public string CustomAccentHex { get; set; } = "";
    public int GlassOpacity { get; set; } = 88;
    public int NotchCornerRadius { get; set; } = 22;
    public int NotchPillWidth { get; set; } = 240;
    public int NotchPillHeight { get; set; } = 34;
    public int NotchHubWidth { get; set; } = 610;
    public int NotchHubHeight { get; set; } = 290;
    public int NotchTopMargin { get; set; } = 10;
    public bool ShowBorderGlow { get; set; } = true;
    public string VisualizerStyle { get; set; } = "bars"; // bars | pixels | wave | off
    public string ProgressBarStyle { get; set; } = "wavy"; // wavy | straight | minimal
    public string UiScale { get; set; } = "default"; // compact | default | large
    public bool ObsSafeGlass { get; set; } = false;

    // Motion
    public string MotionStyle { get; set; } = "spring"; // smooth | spring | bouncy | reduced
    public int AnimationSpeed { get; set; } = 100; // 50..180 %

    // Taskbar
    public bool TaskbarIconsOnly { get; set; } = true;
    public bool TaskbarAutoHide { get; set; } = true;
    public string TaskbarStyle { get; set; } = "islands";
    public string TaskbarEdge { get; set; } = "bottom";
    public double TaskbarHeight { get; set; } = 48;
    public double TaskbarCornerRadius { get; set; } = 16;
    public double TaskbarOpacity { get; set; } = 94;
    public bool HideNativeTaskbar { get; set; } = false;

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
                if (cfg != null) return cfg;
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

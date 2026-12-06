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
    public bool EnableDynamicIsland { get; set; } = true;
    public bool EnableCustomTaskbar { get; set; } = false;
    public bool EnableLauncher { get; set; } = true;
    public bool WidgetsLocked { get; set; } = false;
    public bool LaunchAtStartup { get; set; } = false;

    public bool ShrinkOnMaximized { get; set; } = true;
    public bool ExpandOnDesktop { get; set; } = true;
    public bool HideOnFullscreen { get; set; } = true;
    public string CompactNotchShape { get; set; } = "macos";
    public string MotionStyle { get; set; } = "spring"; // smooth | spring | bouncy
    public int GlassOpacity { get; set; } = 88;

    public string ThemePreset { get; set; } = "obsidian";
    public bool UseWallpaperAccent { get; set; } = true;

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

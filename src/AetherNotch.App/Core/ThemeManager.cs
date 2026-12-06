using System.Windows;
using System.Windows.Media;

namespace AetherNotch.App.Core;

public record ThemePalette(string Name, Color Bg, Color Border, Color Text, Color Muted, Color Accent, bool IsLight);

public sealed class ThemeManager
{
    public static readonly Dictionary<string, ThemePalette> Presets = new()
    {
        ["obsidian"]  = new("Obsidian",  Color.FromArgb(235, 11, 12, 16),   Color.FromArgb(60, 255, 255, 255), Colors.White, Color.FromRgb(156, 163, 175), Color.FromRgb(56, 189, 248), false),
        ["graphite"]  = new("Graphite",  Color.FromArgb(235, 24, 24, 28),   Color.FromArgb(70, 255, 255, 255), Colors.White, Color.FromRgb(161, 161, 170), Color.FromRgb(96, 165, 250), false),
        ["nord"]      = new("Nord",      Color.FromArgb(235, 46, 52, 64),   Color.FromArgb(80, 216, 222, 233), Color.FromRgb(236, 239, 244), Color.FromRgb(216, 222, 233), Color.FromRgb(136, 192, 208), false),
        ["evergreen"] = new("Evergreen", Color.FromArgb(235, 12, 28, 22),   Color.FromArgb(65, 167, 243, 208), Color.FromRgb(236, 253, 245), Color.FromRgb(167, 243, 208), Color.FromRgb(52, 211, 153), false),
        ["porcelain"] = new("Porcelain", Color.FromArgb(238, 242, 244, 248),Color.FromArgb(80, 17, 24, 39),    Color.FromRgb(17, 24, 39), Color.FromRgb(75, 85, 99), Color.FromRgb(37, 99, 235), true),
    };

    public ThemePalette Current { get; private set; } = Presets["obsidian"];

    public void ApplyPreset(string key)
    {
        if (Presets.TryGetValue(key, out var palette))
        {
            Current = palette;
            PushResources(palette);
        }
    }

    public void ApplyWallpaperAccent()
    {
        Color accent = WallpaperAccentService.SampleDesktopAccent(Current.Accent);
        Current = Current with { Accent = accent };
        PushResources(Current);
    }

    private static void PushResources(ThemePalette p)
    {
        var res = Application.Current.Resources;
        res["IslandBgBrush"] = new SolidColorBrush(p.Bg);
        res["IslandBorderBrush"] = new SolidColorBrush(p.Border);
        res["IslandTextBrush"] = new SolidColorBrush(p.Text);
        res["IslandMutedBrush"] = new SolidColorBrush(p.Muted);
        res["IslandAccentBrush"] = new SolidColorBrush(p.Accent);
    }
}

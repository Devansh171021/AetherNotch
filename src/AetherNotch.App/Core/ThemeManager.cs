using System.Windows;
using System.Windows.Media;

namespace AetherNotch.App.Core;

public record ThemePalette(string Name, Color Bg, Color Border, Color Text, Color Muted, Color Accent, bool IsLight);

public sealed class ThemeManager
{
    public static readonly Dictionary<string, ThemePalette> Presets = new()
    {
        ["obsidian"]  = new("Obsidian",  Color.FromArgb(236, 11, 12, 16),   Color.FromArgb(60, 255, 255, 255), Colors.White, Color.FromRgb(156, 163, 175), Color.FromRgb(56, 189, 248), false),
        ["graphite"]  = new("Graphite",  Color.FromArgb(236, 24, 24, 28),   Color.FromArgb(70, 255, 255, 255), Colors.White, Color.FromRgb(161, 161, 170), Color.FromRgb(96, 165, 250), false),
        ["slate"]     = new("Slate",     Color.FromArgb(236, 15, 23, 42),   Color.FromArgb(75, 148, 163, 184), Color.FromRgb(248, 250, 252), Color.FromRgb(148, 163, 184), Color.FromRgb(56, 189, 248), false),
        ["nord"]      = new("Nord",      Color.FromArgb(236, 46, 52, 64),   Color.FromArgb(80, 216, 222, 233), Color.FromRgb(236, 239, 244), Color.FromRgb(216, 222, 233), Color.FromRgb(136, 192, 208), false),
        ["evergreen"] = new("Evergreen", Color.FromArgb(236, 12, 28, 22),   Color.FromArgb(65, 167, 243, 208), Color.FromRgb(236, 253, 245), Color.FromRgb(167, 243, 208), Color.FromRgb(52, 211, 153), false),
        ["espresso"]  = new("Espresso",  Color.FromArgb(236, 26, 19, 15),   Color.FromArgb(75, 199, 178, 163), Color.FromRgb(250, 245, 240), Color.FromRgb(199, 178, 163), Color.FromRgb(245, 158, 11), false),
        ["plum"]      = new("Plum",      Color.FromArgb(236, 24, 15, 36),   Color.FromArgb(75, 196, 181, 253), Color.FromRgb(250, 245, 255), Color.FromRgb(196, 181, 253), Color.FromRgb(192, 132, 252), false),
        ["porcelain"] = new("Porcelain", Color.FromArgb(240, 242, 244, 248),Color.FromArgb(80, 17, 24, 39),    Color.FromRgb(17, 24, 39), Color.FromRgb(75, 85, 99), Color.FromRgb(37, 99, 235), true),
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
        res["IslandCardBrush"] = new SolidColorBrush(p.IsLight ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(20, 255, 255, 255));
    }
}

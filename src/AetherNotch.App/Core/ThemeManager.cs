using System.Windows;
using System.Windows.Media;

namespace AetherNotch.App.Core;

public record ThemePalette(string Name, Color Bg, Color Border, Color Text, Color Muted, Color Accent, bool IsLight);

public sealed class ThemeManager
{
    public static readonly Dictionary<string, ThemePalette> Presets = new()
    {
        ["pureblack"] = new("Pure Black", Color.FromArgb(245, 9, 9, 11),     Color.FromArgb(42, 255, 255, 255), Color.FromRgb(248, 250, 252), Color.FromRgb(148, 152, 165), Color.FromRgb(255, 255, 255), false),
        ["ember"]     = new("Ember Dark", Color.FromArgb(245, 11, 10, 10),   Color.FromArgb(65, 242, 122, 46),  Color.FromRgb(252, 245, 238), Color.FromRgb(166, 154, 144), Color.FromRgb(242, 122, 46),  false),
        ["vivid"]     = new("Vivid",      Color.FromArgb(245, 10, 12, 18),   Color.FromArgb(65, 56, 189, 248),  Color.FromRgb(248, 250, 252), Color.FromRgb(148, 163, 184), Color.FromRgb(56, 189, 248),  false),
        ["silver"]    = new("Silver",     Color.FromArgb(242, 244, 244, 246),Color.FromArgb(55, 15, 23, 42),    Color.FromRgb(15, 23, 42),    Color.FromRgb(100, 116, 139), Color.FromRgb(24, 24, 27),    true),
    };

    public ThemePalette Current { get; private set; } = Presets["ember"];
    public event Action<ThemePalette>? ThemeChanged;

    public string AccentHex => $"#{Current.Accent.R:X2}{Current.Accent.G:X2}{Current.Accent.B:X2}";

    public void ApplyFromConfig(AppConfig cfg)
    {
        if (!Presets.TryGetValue(cfg.ThemePreset, out var palette))
            palette = Presets["ember"];

        Color accent = cfg.TintOutlineFromWallpaper
            ? WallpaperAccentService.SampleDesktopAccent(palette.Accent)
            : palette.Accent;

        byte alpha = (byte)Math.Clamp((int)Math.Round(cfg.ClosedOpacity * 2.55), 120, 255);
        Current = palette with
        {
            Bg = Color.FromArgb(alpha, palette.Bg.R, palette.Bg.G, palette.Bg.B),
            Accent = accent
        };
        PushResources(Current);
        ThemeChanged?.Invoke(Current);
    }

    public void ApplyPreset(string key, bool applyWallpaperAccent = false)
    {
        if (!Presets.TryGetValue(key, out var palette)) palette = Presets["ember"];
        Current = applyWallpaperAccent
            ? palette with { Accent = WallpaperAccentService.SampleDesktopAccent(palette.Accent) }
            : palette;
        PushResources(Current);
        ThemeChanged?.Invoke(Current);
    }

    public void ApplyWallpaperAccent()
    {
        Color accent = WallpaperAccentService.SampleDesktopAccent(Current.Accent);
        Current = Current with { Accent = accent };
        PushResources(Current);
        ThemeChanged?.Invoke(Current);
    }

    private static void PushResources(ThemePalette p)
    {
        var res = Application.Current.Resources;
        res["IslandBgBrush"] = new SolidColorBrush(p.Bg);
        res["IslandBorderBrush"] = new SolidColorBrush(p.Border);
        res["IslandTextBrush"] = new SolidColorBrush(p.Text);
        res["IslandMutedBrush"] = new SolidColorBrush(p.Muted);
        res["IslandAccentBrush"] = new SolidColorBrush(p.Accent);
        res["IslandCardBrush"] = new SolidColorBrush(p.IsLight ? Color.FromArgb(20, 0, 0, 0) : Color.FromArgb(16, 255, 255, 255));
    }
}

using System.Windows;
using System.Windows.Media;

namespace AetherNotch.App.Core;

public record ThemePalette(string Name, Color Bg, Color Border, Color Text, Color Muted, Color Accent, bool IsLight);

public sealed class ThemeManager
{
    public static readonly Dictionary<string, ThemePalette> Presets = new()
    {
        ["cozycat"]   = new("Cozy Cat",  Color.FromArgb(232, 20, 17, 16),   Color.FromArgb(85, 240, 120, 48),  Color.FromRgb(252, 244, 232), Color.FromRgb(186, 168, 152), Color.FromRgb(242, 122, 46), false),
        ["obsidian"]  = new("Obsidian",  Color.FromArgb(228, 10, 12, 16),   Color.FromArgb(52, 255, 255, 255), Colors.White, Color.FromRgb(156, 163, 175), Color.FromRgb(56, 189, 248), false),
        ["graphite"]  = new("Graphite",  Color.FromArgb(230, 24, 24, 28),   Color.FromArgb(62, 255, 255, 255), Colors.White, Color.FromRgb(161, 161, 170), Color.FromRgb(96, 165, 250), false),
        ["slate"]     = new("Slate",     Color.FromArgb(230, 15, 23, 42),   Color.FromArgb(68, 148, 163, 184), Color.FromRgb(248, 250, 252), Color.FromRgb(148, 163, 184), Color.FromRgb(56, 189, 248), false),
        ["nord"]      = new("Nord",      Color.FromArgb(230, 46, 52, 64),   Color.FromArgb(75, 216, 222, 233), Color.FromRgb(236, 239, 244), Color.FromRgb(216, 222, 233), Color.FromRgb(136, 192, 208), false),
        ["evergreen"] = new("Evergreen", Color.FromArgb(230, 12, 28, 22),   Color.FromArgb(62, 167, 243, 208), Color.FromRgb(236, 253, 245), Color.FromRgb(167, 243, 208), Color.FromRgb(52, 211, 153), false),
        ["espresso"]  = new("Espresso",  Color.FromArgb(230, 26, 19, 15),   Color.FromArgb(70, 199, 178, 163), Color.FromRgb(250, 245, 240), Color.FromRgb(199, 178, 163), Color.FromRgb(245, 158, 11), false),
        ["plum"]      = new("Plum",      Color.FromArgb(230, 24, 15, 36),   Color.FromArgb(70, 196, 181, 253), Color.FromRgb(250, 245, 255), Color.FromRgb(196, 181, 253), Color.FromRgb(192, 132, 252), false),
        ["rose"]      = new("Rosé",      Color.FromArgb(228, 34, 16, 24),   Color.FromArgb(72, 251, 113, 133), Color.FromRgb(255, 241, 242), Color.FromRgb(253, 164, 175), Color.FromRgb(251, 113, 133), false),
        ["lavender"]  = new("Lavender",  Color.FromArgb(228, 24, 20, 38),   Color.FromArgb(72, 167, 139, 250), Color.FromRgb(245, 243, 255), Color.FromRgb(196, 181, 253), Color.FromRgb(167, 139, 250), false),
        ["sakura"]    = new("Sakura",    Color.FromArgb(232, 252, 238, 243),Color.FromArgb(85, 244, 114, 182), Color.FromRgb(54, 22, 36), Color.FromRgb(131, 68, 96), Color.FromRgb(236, 72, 153), true),
        ["porcelain"] = new("Porcelain", Color.FromArgb(235, 242, 244, 248),Color.FromArgb(78, 17, 24, 39),    Color.FromRgb(17, 24, 39), Color.FromRgb(75, 85, 99), Color.FromRgb(37, 99, 235), true),
    };

    public ThemePalette Current { get; private set; } = Presets["cozycat"];
    public event Action<ThemePalette>? ThemeChanged;

    public string AccentHex => $"#{Current.Accent.R:X2}{Current.Accent.G:X2}{Current.Accent.B:X2}";

    public void ApplyFromConfig(AppConfig cfg)
    {
        if (!Presets.TryGetValue(cfg.ThemePreset, out var palette))
            palette = Presets["cozycat"];

        byte alpha = cfg.ObsSafeGlass
            ? (byte)252
            : (byte)Math.Clamp((int)Math.Round(cfg.GlassOpacity * 2.55), 100, 252);

        Color accent = palette.Accent;
        if (cfg.UseWallpaperAccent)
        {
            accent = WallpaperAccentService.SampleDesktopAccent(accent);
        }
        else if (!string.IsNullOrWhiteSpace(cfg.CustomAccentHex))
        {
            try { accent = (Color)ColorConverter.ConvertFromString(cfg.CustomAccentHex); }
            catch { }
        }

        Color border = cfg.ShowBorderGlow
            ? Color.FromArgb(95, accent.R, accent.G, accent.B)
            : Color.FromArgb(32, palette.Border.R, palette.Border.G, palette.Border.B);

        Current = palette with
        {
            Bg = Color.FromArgb(alpha, palette.Bg.R, palette.Bg.G, palette.Bg.B),
            Border = border,
            Accent = accent
        };
        PushResources(Current);
        ThemeChanged?.Invoke(Current);
    }

    public void ApplyPreset(string key, bool applyWallpaperAccent = false)
    {
        if (Presets.TryGetValue(key, out var palette))
        {
            Current = palette;
            if (applyWallpaperAccent)
                Current = Current with { Accent = WallpaperAccentService.SampleDesktopAccent(Current.Accent) };
            PushResources(Current);
            ThemeChanged?.Invoke(Current);
        }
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
        res["IslandCardBrush"] = new SolidColorBrush(p.IsLight ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(18, 255, 255, 255));
    }
}

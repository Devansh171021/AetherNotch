using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AetherNotch.App.Plugins;

/// <summary>
/// Renders Fenn-compatible declarative JSON UI trees emitted by stdio plugins into native WPF controls.
/// Supports: row, col, stack, card, spacer, divider, text, icon, progress, ring, sparkline, button, toggle, slider.
/// </summary>
public static class DeclarativeUiRenderer
{
    private static readonly Dictionary<string, string> IconGlyphs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cpu"] = "\uE950",
        ["battery"] = "\uE83F",
        ["bell"] = "\uEA8F",
        ["music"] = "\uE8D6",
        ["sun"] = "\uE706",
        ["globe"] = "\uE774",
        ["terminal"] = "\uE756",
        ["sparkles"] = "\uE734",
        ["puzzle-piece"] = "\uEA86",
        ["check"] = "\uE73E",
        ["play"] = "\uE768",
        ["pause"] = "\uE769"
    };

    public static FrameworkElement Render(JsonElement node, Action<string, string, object?> emitEvent)
    {
        string type = node.TryGetProperty("type", out var t) ? (t.GetString() ?? "text") : "text";
        return type switch
        {
            "row" => RenderStack(node, Orientation.Horizontal, emitEvent),
            "col" or "column" => RenderStack(node, Orientation.Vertical, emitEvent),
            "stack" => RenderOverlay(node, emitEvent),
            "card" => RenderCard(node, emitEvent),
            "spacer" => new Border { Width = 8, Height = 8 },
            "divider" => new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Margin = new Thickness(0, 4, 0, 4) },
            "text" => RenderText(node),
            "icon" => RenderIcon(node),
            "progress" => RenderProgress(node),
            "ring" => RenderRing(node),
            "sparkline" => RenderSparkline(node),
            "button" => RenderButton(node, emitEvent),
            "toggle" => RenderToggle(node, emitEvent),
            "slider" => RenderSlider(node, emitEvent),
            _ => RenderText(node)
        };
    }

    private static Brush ResolveBrush(JsonElement node, string prop = "color", string fallbackToken = "text")
    {
        string tok = node.TryGetProperty(prop, out var c) ? (c.GetString() ?? fallbackToken) : fallbackToken;
        if (tok.StartsWith("#"))
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(tok)); } catch { }
        }
        return tok switch
        {
            "accent" => (Brush)Application.Current.FindResource("IslandAccentBrush"),
            "dim" or "muted" => (Brush)Application.Current.FindResource("IslandMutedBrush"),
            "faint" => new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)),
            "on_accent" => new SolidColorBrush(Color.FromRgb(11, 12, 16)),
            _ => (Brush)Application.Current.FindResource("IslandTextBrush")
        };
    }

    private static FrameworkElement RenderStack(JsonElement node, Orientation orient, Action<string, string, object?> emit)
    {
        var sp = new StackPanel { Orientation = orient, VerticalAlignment = VerticalAlignment.Center };
        if (node.TryGetProperty("children", out var ch) && ch.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in ch.EnumerateArray())
            {
                var el = Render(child, emit);
                el.Margin = orient == Orientation.Horizontal ? new Thickness(0, 0, 6, 0) : new Thickness(0, 0, 0, 4);
                sp.Children.Add(el);
            }
        }
        return sp;
    }

    private static FrameworkElement RenderOverlay(JsonElement node, Action<string, string, object?> emit)
    {
        var g = new Grid();
        if (node.TryGetProperty("children", out var ch) && ch.ValueKind == JsonValueKind.Array)
            foreach (var child in ch.EnumerateArray()) g.Children.Add(Render(child, emit));
        return g;
    }

    private static FrameworkElement RenderCard(JsonElement node, Action<string, string, object?> emit)
    {
        var b = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8)
        };
        if (node.TryGetProperty("child", out var child)) b.Child = Render(child, emit);
        else if (node.TryGetProperty("children", out _)) b.Child = RenderStack(node, Orientation.Vertical, emit);
        return b;
    }

    private static FrameworkElement RenderText(JsonElement node)
    {
        string val = node.TryGetProperty("value", out var v) ? (v.GetString() ?? "") :
                     (node.TryGetProperty("text", out var v2) ? (v2.GetString() ?? "") : "");
        double size = node.TryGetProperty("size", out var sz) && sz.TryGetDouble(out double d) ? d : 11.5;
        bool bold = node.TryGetProperty("bold", out var b) && b.ValueKind == JsonValueKind.True;
        return new TextBlock
        {
            Text = val,
            Foreground = ResolveBrush(node),
            FontSize = size,
            FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static FrameworkElement RenderIcon(JsonElement node)
    {
        string name = node.TryGetProperty("name", out var n) ? (n.GetString() ?? "puzzle-piece") : "puzzle-piece";
        string glyph = IconGlyphs.TryGetValue(name, out var g) ? g : "\uEA86";
        return new TextBlock
        {
            FontFamily = new FontFamily("Segoe Fluent Icons"),
            Text = glyph,
            Foreground = ResolveBrush(node, "color", "accent"),
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static FrameworkElement RenderProgress(JsonElement node)
    {
        double val = node.TryGetProperty("value", out var v) && v.TryGetDouble(out double d) ? Math.Clamp(d, 0, 1) : 0;
        var track = new Border { Height = 6, Width = 120, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)) };
        var fill = new Border { Height = 6, Width = Math.Max(4, 120 * val), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3), Background = ResolveBrush(node, "color", "accent") };
        track.Child = fill;
        return track;
    }

    private static FrameworkElement RenderRing(JsonElement node)
    {
        double val = node.TryGetProperty("value", out var v) && v.TryGetDouble(out double d) ? Math.Clamp(d, 0, 1) : 0;
        var g = new Grid { Width = 36, Height = 36 };
        g.Children.Add(new Ellipse { Stroke = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), StrokeThickness = 3.5 });
        g.Children.Add(new Ellipse { Stroke = ResolveBrush(node, "color", "accent"), StrokeThickness = 3.5, StrokeDashArray = new DoubleCollection { val * 28, 28 } });
        g.Children.Add(new TextBlock { Text = $"{(int)(val * 100)}%", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = ResolveBrush(node), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        return g;
    }

    private static FrameworkElement RenderSparkline(JsonElement node)
    {
        var poly = new Polyline { Stroke = ResolveBrush(node, "color", "accent"), StrokeThickness = 1.8, Width = 110, Height = 26 };
        if (node.TryGetProperty("values", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            var vals = arr.EnumerateArray().Select(x => x.TryGetDouble(out double d) ? d : 0).ToList();
            if (vals.Count > 1)
            {
                double max = Math.Max(1e-5, vals.Max());
                for (int i = 0; i < vals.Count; i++)
                    poly.Points.Add(new Point(i * (110.0 / (vals.Count - 1)), 24.0 - (vals[i] / max) * 22.0));
            }
        }
        return poly;
    }

    private static FrameworkElement RenderButton(JsonElement node, Action<string, string, object?> emit)
    {
        string id = node.TryGetProperty("id", out var i) ? (i.GetString() ?? "btn") : "btn";
        string label = node.TryGetProperty("label", out var l) ? (l.GetString() ?? "Click") : "Click";
        var btn = new Button
        {
            Content = label,
            Padding = new Thickness(8, 3, 8, 3),
            Background = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
            Foreground = ResolveBrush(node),
            BorderThickness = new Thickness(0),
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        btn.Click += (_, _) => emit(id, "click", null);
        return btn;
    }

    private static FrameworkElement RenderToggle(JsonElement node, Action<string, string, object?> emit)
    {
        string id = node.TryGetProperty("id", out var i) ? (i.GetString() ?? "toggle") : "toggle";
        string label = node.TryGetProperty("label", out var l) ? (l.GetString() ?? "") : "";
        bool isChecked = node.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.True;
        var cb = new CheckBox { Content = label, IsChecked = isChecked, Foreground = ResolveBrush(node), FontSize = 11 };
        cb.Checked += (_, _) => emit(id, "change", true);
        cb.Unchecked += (_, _) => emit(id, "change", false);
        return cb;
    }

    private static FrameworkElement RenderSlider(JsonElement node, Action<string, string, object?> emit)
    {
        string id = node.TryGetProperty("id", out var i) ? (i.GetString() ?? "slider") : "slider";
        double val = node.TryGetProperty("value", out var v) && v.TryGetDouble(out double d) ? d : 0.5;
        var sld = new Slider { Minimum = 0, Maximum = 1, Value = val, Width = 100, VerticalAlignment = VerticalAlignment.Center };
        sld.ValueChanged += (_, e) => emit(id, "change", e.NewValue);
        return sld;
    }
}

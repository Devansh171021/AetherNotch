using System.Windows;

namespace AetherNotch.App.UI;

public enum TaskbarStyle { Islands, Dock, Full }
public enum TaskbarEdge { Bottom, Top, Left, Right }

public sealed class TaskbarConfig
{
    public TaskbarStyle Style { get; set; } = TaskbarStyle.Dock;
    public TaskbarEdge Edge { get; set; } = TaskbarEdge.Bottom;
    public double BarHeight { get; set; } = 48;
    public double CornerRadius { get; set; } = 16;
    public double EdgeMargin { get; set; } = 10;
    public double HorizontalPadding { get; set; } = 24;
    public double IconSize { get; set; } = 28;
    public double OpacityPercent { get; set; } = 92;
    public bool AutoHideOnMaximized { get; set; } = true;
}

public partial class TaskbarWindow : Window
{
    private readonly App _app;
    public TaskbarConfig Config { get; } = new();

    public TaskbarWindow(App app)
    {
        InitializeComponent();
        _app = app;
        ApplyConfig();
    }

    public void ApplyConfig()
    {
        Height = Config.BarHeight;
        TaskbarShell.CornerRadius = Config.Style == TaskbarStyle.Full ? new CornerRadius(0) : new CornerRadius(Config.CornerRadius);
        Width = Config.Style == TaskbarStyle.Full
            ? SystemParameters.PrimaryScreenWidth
            : Math.Min(760, SystemParameters.PrimaryScreenWidth - Config.HorizontalPadding * 2);
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = Config.Edge == TaskbarEdge.Top
            ? Config.EdgeMargin
            : SystemParameters.PrimaryScreenHeight - Height - Config.EdgeMargin;
        Opacity = Math.Clamp(Config.OpacityPercent / 100.0, 0.3, 1.0);
    }
}

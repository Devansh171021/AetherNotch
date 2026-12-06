using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace AetherNotch.App.UI;

public enum TaskbarStyle { Islands, Dock, Full }
public enum TaskbarEdge { Bottom, Top }

public sealed class TaskbarConfig
{
    public TaskbarStyle Style { get; set; } = TaskbarStyle.Dock;
    public TaskbarEdge Edge { get; set; } = TaskbarEdge.Bottom;
    public double BarHeight { get; set; } = 48;
    public double CornerRadius { get; set; } = 16;
    public double EdgeMargin { get; set; } = 10;
    public double OpacityPercent { get; set; } = 94;
    public bool HideNativeTaskbar { get; set; } = false;
}

public partial class TaskbarWindow : Window
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private readonly App _app;
    private readonly DispatcherTimer _refreshTimer;
    public TaskbarConfig Config { get; } = new();

    public TaskbarWindow(App app)
    {
        InitializeComponent();
        _app = app;
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _refreshTimer.Tick += (_, _) => { TrayClock.Text = DateTime.Now.ToString("HH:mm"); RefreshRunningApps(); };
        _refreshTimer.Start();
        ApplyConfig();
    }

    public void ApplyConfig()
    {
        Height = Config.BarHeight;
        UnifiedShell.CornerRadius = Config.Style == TaskbarStyle.Full ? new CornerRadius(0) : new CornerRadius(Config.CornerRadius);
        Width = Config.Style == TaskbarStyle.Full
            ? SystemParameters.PrimaryScreenWidth
            : (Config.Style == TaskbarStyle.Islands ? SystemParameters.PrimaryScreenWidth - 36 : Math.Min(780, SystemParameters.PrimaryScreenWidth - 48));
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = Config.Edge == TaskbarEdge.Top
            ? Config.EdgeMargin
            : SystemParameters.PrimaryScreenHeight - Height - (Config.Style == TaskbarStyle.Full ? 0 : Config.EdgeMargin);
        Opacity = Math.Clamp(Config.OpacityPercent / 100.0, 0.35, 1.0);

        SetNativeTaskbarVisible(!Config.HideNativeTaskbar);
        RefreshRunningApps();
    }

    public void RestoreNativeTaskbar() => SetNativeTaskbarVisible(true);

    private static void SetNativeTaskbarVisible(bool visible)
    {
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        if (tray != IntPtr.Zero) ShowWindow(tray, visible ? 5 : 0);
    }

    private void RefreshRunningApps()
    {
        if (!IsVisible) return;
        AppsDock.Children.Clear();
        int added = 0;
        EnumWindows((hwnd, _) =>
        {
            if (added >= 7 || !IsWindowVisible(hwnd)) return true;
            int len = GetWindowTextLength(hwnd);
            if (len <= 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            string title = sb.ToString();
            if (title is "Program Manager" or "AetherNotch" || title.StartsWith("AetherNotch")) return true;

            string shortTitle = title.Length > 14 ? title[..13] + "…" : title;
            var btn = new Button
            {
                Content = shortTitle,
                Margin = new Thickness(3, 0, 3, 0),
                Padding = new Thickness(9, 4, 9, 4),
                Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
                Foreground = (Brush)FindResource("IslandTextBrush"),
                BorderThickness = new Thickness(0),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            IntPtr target = hwnd;
            btn.Click += (_, _) => SetForegroundWindow(target);
            AppsDock.Children.Add(btn);
            added++;
            return true;
        }, IntPtr.Zero);
    }

    private void OnStartClick(object sender, RoutedEventArgs e) => _app.ToggleLauncher();
}

using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public enum TaskbarStyle { Islands, Dock, Full }
public enum TaskbarEdge { Bottom, Top }

public sealed class TaskbarConfig
{
    public TaskbarStyle Style { get; set; } = TaskbarStyle.Islands;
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
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private readonly App _app;
    private readonly DispatcherTimer _refreshTimer;
    private readonly QuickSettingsFlyout _flyout;
    public TaskbarConfig Config { get; } = new();

    public TaskbarWindow(App app)
    {
        _app = app;
        InitializeComponent();
        _flyout = new QuickSettingsFlyout(app);
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _refreshTimer.Tick += (_, _) =>
        {
            TrayClock.Text = DateTime.Now.ToString("HH:mm");
            TrayDate.Text = DateTime.Now.ToString("MMM d");
            RefreshRunningApps();
        };
        _refreshTimer.Start();
        ApplyConfig();
    }

    public void ApplyConfig()
    {
        Height = Config.BarHeight;
        bool isIslands = Config.Style == TaskbarStyle.Islands;
        bool isFull = Config.Style == TaskbarStyle.Full;

        UnifiedBackdrop.Visibility = isIslands ? Visibility.Collapsed : Visibility.Visible;
        UnifiedBackdrop.CornerRadius = isFull ? new CornerRadius(0) : new CornerRadius(Config.CornerRadius);

        foreach (var pill in new[] { LeftPill, CenterPill, RightPill })
        {
            pill.CornerRadius = new CornerRadius(Config.CornerRadius);
            pill.Background = isIslands ? (Brush)FindResource("IslandBgBrush") : Brushes.Transparent;
            pill.BorderThickness = isIslands ? new Thickness(1) : new Thickness(0);
        }

        Width = isFull || isIslands
            ? SystemParameters.PrimaryScreenWidth - (isFull ? 0 : 20)
            : Math.Min(780, SystemParameters.PrimaryScreenWidth - 48);

        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = Config.Edge == TaskbarEdge.Top
            ? (isFull ? 0 : Config.EdgeMargin)
            : SystemParameters.PrimaryScreenHeight - Height - (isFull ? 0 : Config.EdgeMargin);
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
        IntPtr fg = GetForegroundWindow();
        AppsDock.Children.Clear();
        int added = 0;

        EnumWindows((hwnd, _) =>
        {
            if (added >= 10 || !IsWindowVisible(hwnd)) return true;
            int len = GetWindowTextLength(hwnd);
            if (len <= 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            string title = sb.ToString();
            if (title is "Program Manager" or "AetherNotch" || title.StartsWith("AetherNotch")) return true;

            var iconBmp = WindowIconHelper.GetWindowIcon(hwnd);
            uint pid = WindowIconHelper.GetProcessId(hwnd);
            bool isActive = hwnd == fg;

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            if (iconBmp != null)
            {
                stack.Children.Add(new Image { Source = iconBmp, Width = 22, Height = 22, Margin = new Thickness(0, 1, 0, 2) });
            }
            else
            {
                stack.Children.Add(new TextBlock
                {
                    Text = title.Length > 2 ? title[..2].ToUpperInvariant() : title,
                    Foreground = (Brush)FindResource("IslandTextBrush"),
                    FontSize = 11, FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 4)
                });
            }

            stack.Children.Add(new Ellipse
            {
                Width = isActive ? 12 : 4,
                Height = 3,
                Fill = isActive ? (Brush)FindResource("IslandAccentBrush") : new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                HorizontalAlignment = HorizontalAlignment.Center
            });

            var btn = new Button
            {
                Content = stack,
                Style = (Style)FindResource("TbIconBtn"),
                Width = 36,
                Height = 36,
                Margin = new Thickness(2, 0, 2, 0),
                ToolTip = $"{title}\n(Scroll mouse wheel to adjust app volume)"
            };
            IntPtr target = hwnd;
            btn.Click += (_, _) => SetForegroundWindow(target);
            btn.MouseWheel += (_, e) =>
            {
                if (pid > 0)
                {
                    var cur = _app.AudioMixer.GetActiveSessions().FirstOrDefault(s => s.ProcessId == (int)pid);
                    if (cur != null) _app.AudioMixer.SetAppVolume((int)pid, cur.Volume + (e.Delta > 0 ? 0.06f : -0.06f));
                }
            };
            AppsDock.Children.Add(btn);
            added++;
            return true;
        }, IntPtr.Zero);
    }

    private void OnStartClick(object s, RoutedEventArgs e) => _app.ToggleLauncher();
    private void OnQuickSettingsClick(object s, RoutedEventArgs e)
    {
        if (_flyout.IsVisible) _flyout.Hide();
        else _flyout.ShowAnchored(Config.Edge == TaskbarEdge.Top);
    }
}

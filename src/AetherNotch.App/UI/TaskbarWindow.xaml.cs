using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    public bool IconsOnly { get; set; } = true;
    public bool AutoHide { get; set; } = true;
}

public partial class TaskbarWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int DWMWA_CLOAKED = 14;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int idx);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int val, int size);

    private readonly App _app;
    private readonly DispatcherTimer _refreshTimer;
    private readonly DispatcherTimer _hoverTimer;
    private readonly QuickSettingsFlyout _flyout;
    private bool _autoHidden;
    private long _lastHoverTick;
    private double _shownTop;
    private double _hiddenTop;

    public TaskbarConfig Config { get; } = new();

    public TaskbarWindow(App app)
    {
        _app = app;
        InitializeComponent();
        _flyout = new QuickSettingsFlyout(app);
        Loaded += (_, _) => GlassBackdrop.ApplyToolWindowStyle(this);

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        _refreshTimer.Tick += (_, _) =>
        {
            TrayClock.Text = DateTime.Now.ToString("HH:mm");
            TrayDate.Text = DateTime.Now.ToString("MMM d");
            RefreshRunningApps();
        };
        _refreshTimer.Start();

        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _hoverTimer.Tick += (_, _) => CheckAutoHideHover();
        _hoverTimer.Start();

        ApplyConfig();
    }

    public void ApplyConfig()
    {
        Height = Config.BarHeight;
        bool isIslands = Config.Style == TaskbarStyle.Islands;
        bool isFull = Config.Style == TaskbarStyle.Full;

        LeftPill.Visibility = Config.IconsOnly ? Visibility.Collapsed : Visibility.Visible;
        RightPill.Visibility = Config.IconsOnly ? Visibility.Collapsed : Visibility.Visible;

        UnifiedBackdrop.Visibility = (isIslands || Config.IconsOnly) ? Visibility.Collapsed : Visibility.Visible;
        UnifiedBackdrop.CornerRadius = isFull ? new CornerRadius(0) : new CornerRadius(Config.CornerRadius);

        foreach (var pill in new[] { LeftPill, CenterPill, RightPill })
        {
            pill.CornerRadius = new CornerRadius(Config.CornerRadius);
            pill.Background = (isIslands || Config.IconsOnly) ? (Brush)FindResource("IslandBgBrush") : Brushes.Transparent;
            pill.BorderThickness = (isIslands || Config.IconsOnly) ? new Thickness(1) : new Thickness(0);
        }

        Width = Config.IconsOnly
            ? Math.Min(680, SystemParameters.PrimaryScreenWidth - 48)
            : (isFull || isIslands
                ? SystemParameters.PrimaryScreenWidth - (isFull ? 0 : 20)
                : Math.Min(780, SystemParameters.PrimaryScreenWidth - 48));

        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        _shownTop = Config.Edge == TaskbarEdge.Top
            ? (isFull ? 0 : Config.EdgeMargin)
            : SystemParameters.PrimaryScreenHeight - Height - (isFull ? 0 : Config.EdgeMargin);
        _hiddenTop = Config.Edge == TaskbarEdge.Top
            ? -Height - 8
            : SystemParameters.PrimaryScreenHeight + 8;

        if (!Config.AutoHide)
        {
            _autoHidden = false;
            IsHitTestVisible = true;
            BeginAnimation(TopProperty, null);
            BeginAnimation(OpacityProperty, null);
            Top = _shownTop;
            Opacity = Math.Clamp(Config.OpacityPercent / 100.0, 0.35, 1.0);
        }
        else if (!_autoHidden)
        {
            Top = _shownTop;
            Opacity = Math.Clamp(Config.OpacityPercent / 100.0, 0.35, 1.0);
        }

        SetNativeTaskbarVisible(!Config.HideNativeTaskbar);
        RefreshRunningApps();
    }

    private void CheckAutoHideHover()
    {
        if (!IsVisible || !Config.AutoHide) return;
        if (!GetCursorPos(out POINT pt)) return;

        // Convert physical cursor pixels to WPF DIPs
        var src = PresentationSource.FromVisual(this);
        double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        double cx = pt.X / dpiX;
        double cy = pt.Y / dpiY;

        double scrH = SystemParameters.PrimaryScreenHeight;
        bool atEdge = Config.Edge == TaskbarEdge.Top ? cy <= 8 : cy >= scrH - 8;
        bool overBar = !_autoHidden
            && cx >= Left - 16 && cx <= Left + Width + 16
            && cy >= _shownTop - 14 && cy <= _shownTop + Height + 14;

        if (atEdge || overBar || _flyout.IsVisible)
        {
            _lastHoverTick = Environment.TickCount64;
            if (_autoHidden)
            {
                _autoHidden = false;
                IsHitTestVisible = true;
                AnimateAutoHide(_shownTop, Math.Clamp(Config.OpacityPercent / 100.0, 0.35, 1.0));
            }
        }
        else if (!_autoHidden && Environment.TickCount64 - _lastHoverTick > 450)
        {
            _autoHidden = true;
            IsHitTestVisible = false;
            AnimateAutoHide(_hiddenTop, 0.0);
        }
    }

    private void AnimateAutoHide(double targetTop, double targetOpacity)
    {
        var dur = TimeSpan.FromMilliseconds(200);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(targetOpacity, dur) { EasingFunction = ease });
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
        uint selfPid = (uint)Environment.ProcessId;
        AppsDock.Children.Clear();
        int added = 0;

        EnumWindows((hwnd, _) =>
        {
            if (added >= 14 || !IsWindowVisible(hwnd)) return true;

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;

            uint pid = WindowIconHelper.GetProcessId(hwnd);
            if (pid == 0 || pid == selfPid) return true;

            int len = GetWindowTextLength(hwnd);
            if (len <= 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            string title = sb.ToString();
            if (title is "Program Manager" or "Windows Input Experience" or "Settings" && pid == 0) return true;

            var iconBmp = WindowIconHelper.GetWindowIcon(hwnd);
            if (iconBmp == null) return true; // Keep real Windows app icons only

            bool isActive = hwnd == fg;

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            stack.Children.Add(new Image { Source = iconBmp, Width = 24, Height = 24, Margin = new Thickness(0, 1, 0, 2) });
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
                Width = 38,
                Height = 38,
                Margin = new Thickness(2, 0, 2, 0),
                ToolTip = $"{title}\n(Scroll mouse wheel to adjust app volume)"
            };
            IntPtr target = hwnd;
            btn.Click += (_, _) => SetForegroundWindow(target);
            btn.MouseWheel += (_, e) =>
            {
                var cur = _app.AudioMixer.GetActiveSessions().FirstOrDefault(s => s.ProcessId == (int)pid);
                if (cur != null) _app.AudioMixer.SetAppVolume((int)pid, cur.Volume + (e.Delta > 0 ? 0.06f : -0.06f));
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

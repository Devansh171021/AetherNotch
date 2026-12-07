using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using AetherNotch.App.Core;
using WinForms = System.Windows.Forms;

namespace AetherNotch.App.UI;

public partial class TaskbarWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int DWMWA_CLOAKED = 14;
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;
    private const uint WM_CLOSE = 0x0010;
    private const byte VK_LWIN = 0x5B;
    private const byte VK_S = 0x53;
    private const byte VK_N = 0x4E;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int idx);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int val, int size);

    private readonly App _app;
    private readonly DispatcherTimer _refreshTimer;
    private readonly DispatcherTimer _hoverTimer;
    private readonly QuickSettingsFlyout _flyout;
    private bool _autoHidden;
    private long _lastHoverTick;
    private double _shownTop;
    private double _hiddenTop;

    public TaskbarWindow(App app)
    {
        _app = app;
        InitializeComponent();
        _flyout = new QuickSettingsFlyout(app);
        Loaded += (_, _) => GlassBackdrop.ApplyToolWindowStyle(this);

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.0) };
        _refreshTimer.Tick += (_, _) => RefreshBar();
        _refreshTimer.Start();

        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _hoverTimer.Tick += (_, _) => CheckAutoHideHover();
        _hoverTimer.Start();

        ApplyConfig();
    }

    public void ApplyConfig()
    {
        var c = _app.Config;
        double rad = Math.Clamp(c.TaskbarCornerRadius, 8, 26);
        byte alpha = (byte)Math.Clamp((int)Math.Round(c.TaskbarOpacity * 2.55), 140, 252);
        bool isLight = c.ThemePreset == "silver";
        var bg = new SolidColorBrush(isLight ? Color.FromArgb(alpha, 244, 244, 246) : Color.FromArgb(alpha, 9, 9, 11));
        var bd = new SolidColorBrush(isLight ? Color.FromArgb(42, 15, 23, 42) : Color.FromArgb(36, 255, 255, 255));

        foreach (var pill in new[] { LeftPill, CenterPill, RightPill })
        {
            pill.CornerRadius = new CornerRadius(rad);
            pill.Background = bg;
            pill.BorderBrush = bd;
            pill.Height = Math.Clamp(c.TaskbarIconSize + 12, 42, 58);
        }

        Width = SystemParameters.PrimaryScreenWidth - 16;
        Height = Math.Clamp(c.TaskbarIconSize + 28, 58, 76);
        Left = 8;
        _shownTop = c.TaskbarEdge == "top" ? 4 : SystemParameters.PrimaryScreenHeight - Height - 4;
        _hiddenTop = c.TaskbarEdge == "top" ? -Height - 8 : SystemParameters.PrimaryScreenHeight + 8;

        if (c.TaskbarVisibility == "always")
        {
            _autoHidden = false;
            IsHitTestVisible = true;
            BeginAnimation(TopProperty, null);
            BeginAnimation(OpacityProperty, null);
            Top = _shownTop;
            Opacity = 1.0;
        }
        else if (!_autoHidden)
        {
            Top = _shownTop;
            Opacity = 1.0;
        }

        SetNativeTaskbarVisible(!(c.EnableCustomTaskbar && c.HideNativeTaskbar));
        RefreshBar();
    }

    public void RestoreNativeTaskbar() => SetNativeTaskbarVisible(true);

    private static void SetNativeTaskbarVisible(bool visible)
    {
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        if (tray != IntPtr.Zero) ShowWindow(tray, visible ? 5 : 0);
    }

    private void CheckAutoHideHover()
    {
        if (!IsVisible) return;
        string mode = _app.Config.TaskbarVisibility;
        if (mode == "always") return;

        bool shouldHideWhenAway = mode == "autohide";
        if (mode == "smart")
        {
            IntPtr fg = GetForegroundWindow();
            shouldHideWhenAway = fg != IntPtr.Zero && IsZoomed(fg);
        }

        if (!shouldHideWhenAway)
        {
            if (_autoHidden) { _autoHidden = false; IsHitTestVisible = true; AnimateDock(_shownTop, 1.0); }
            return;
        }

        if (!GetCursorPos(out POINT pt)) return;
        var src = PresentationSource.FromVisual(this);
        double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        double cx = pt.X / dpiX;
        double cy = pt.Y / dpiY;

        double scrH = SystemParameters.PrimaryScreenHeight;
        bool atTop = _app.Config.TaskbarEdge == "top";
        bool atEdge = atTop ? cy <= 8 : cy >= scrH - 8;
        bool overDock = !_autoHidden && cx >= Left && cx <= Left + Width && cy >= _shownTop - 8 && cy <= _shownTop + Height + 8;

        if (atEdge || overDock || _flyout.IsVisible)
        {
            _lastHoverTick = Environment.TickCount64;
            if (_autoHidden) { _autoHidden = false; IsHitTestVisible = true; AnimateDock(_shownTop, 1.0); }
        }
        else if (!_autoHidden && Environment.TickCount64 - _lastHoverTick > 420)
        {
            _autoHidden = true;
            IsHitTestVisible = false;
            AnimateDock(_hiddenTop, 0.0);
        }
    }

    private void AnimateDock(double targetTop, double targetOp)
    {
        var dur = TimeSpan.FromMilliseconds(200);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(targetOp, dur) { EasingFunction = ease });
    }

    private void RefreshBar()
    {
        if (!IsVisible) return;
        string fmt = _app.Config.TimeFormat == "24h" ? "HH:mm" : "h:mm tt";
        TrayClock.Text = DateTime.Now.ToString(fmt);
        TrayDate.Text = DateTime.Now.ToString("MMM d");
        int bat = (int)Math.Round((double)Math.Clamp(WinForms.SystemInformation.PowerStatus.BatteryLifePercent * 100f, 0f, 100f));
        TrayBat.Text = $"{bat}%";

        IntPtr fg = GetForegroundWindow();
        uint selfPid = (uint)Environment.ProcessId;
        var runningByKey = new Dictionary<string, (IntPtr hwnd, uint pid, string title, string exe, ImageSource icon, bool active)>(StringComparer.OrdinalIgnoreCase);

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;
            if ((GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return true;
            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;

            uint pid = WindowIconHelper.GetProcessId(hwnd);
            if (pid == 0 || pid == selfPid) return true;

            int len = GetWindowTextLength(hwnd);
            if (len <= 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hwnd, sb, sb.Capacity);
            string title = sb.ToString();
            if (title is "Program Manager" or "Windows Input Experience") return true;

            var icon = WindowIconHelper.GetWindowIcon(hwnd);
            if (icon == null) return true;

            string exe = WindowIconHelper.GetProcessExePath(pid) ?? "";
            string key = !string.IsNullOrEmpty(exe) ? exe : $"pid:{pid}";
            bool active = hwnd == fg;
            if (runningByKey.TryGetValue(key, out var ex))
                runningByKey[key] = (active ? hwnd : ex.hwnd, pid, active ? title : ex.title, exe, icon, ex.active || active);
            else
                runningByKey[key] = (hwnd, pid, title, exe, icon, active);
            return true;
        }, IntPtr.Zero);

        AppsDock.Children.Clear();
        double iconSz = Math.Clamp(_app.Config.TaskbarIconSize - 10, 20, 34);
        var pinnedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool anyPinned = false;

        foreach (string exePath in _app.Config.PinnedAppPaths)
        {
            if (!File.Exists(exePath)) continue;
            pinnedSet.Add(exePath);
            bool isRun = runningByKey.TryGetValue(exePath, out var r);
            ImageSource? icon = isRun ? r.icon : null;
            if (icon == null) continue;
            AppsDock.Children.Add(BuildAppIconButton(r.hwnd, r.pid, r.title, exePath, icon, isRun, isRun && r.active, true, iconSz));
            anyPinned = true;
        }

        var unpinned = runningByKey.Where(kv => !pinnedSet.Contains(kv.Key)).Take(12).ToList();
        if (anyPinned && unpinned.Count > 0)
            AppsDock.Children.Add(new Border { Width = 1, Height = 22, Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Margin = new Thickness(5, 0, 5, 0) });

        foreach (var kv in unpinned)
            AppsDock.Children.Add(BuildAppIconButton(kv.Value.hwnd, kv.Value.pid, kv.Value.title, kv.Value.exe, kv.Value.icon, true, kv.Value.active, false, iconSz));
    }

    private Button BuildAppIconButton(IntPtr hwnd, uint pid, string title, string exe, ImageSource icon, bool running, bool active, bool pinned, double iconSz)
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(new Image { Source = icon, Width = iconSz, Height = iconSz, Margin = new Thickness(0, 1, 0, 2) });
        stack.Children.Add(new Rectangle
        {
            Width = active ? 14 : (running ? 4 : 0),
            Height = 3,
            RadiusX = 1.5, RadiusY = 1.5,
            Fill = active ? (Brush)FindResource("IslandAccentBrush") : new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center
        });

        var btn = new Button
        {
            Content = stack,
            Style = (Style)FindResource("DockIconBtn"),
            Width = iconSz + 14,
            Height = iconSz + 14,
            Margin = new Thickness(2, 0, 2, 0),
            ToolTip = $"{title}\n(Scroll to adjust app volume • Right-click to Pin/Close)"
        };

        btn.MouseEnter += (_, _) => AnimateIconHover(btn, true);
        btn.MouseLeave += (_, _) => AnimateIconHover(btn, false);
        btn.Click += (_, _) =>
        {
            if (hwnd != IntPtr.Zero) { if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE); SetForegroundWindow(hwnd); }
            else if (!string.IsNullOrEmpty(exe) && File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        };
        btn.MouseWheel += (_, e) =>
        {
            if (pid > 0)
            {
                var cur = _app.AudioMixer.GetActiveSessions().FirstOrDefault(s => s.ProcessId == (int)pid);
                if (cur != null) _app.AudioMixer.SetAppVolume((int)pid, cur.Volume + (e.Delta > 0 ? 0.06f : -0.06f));
            }
        };

        var ctx = new ContextMenu();
        if (!string.IsNullOrEmpty(exe))
        {
            var miPin = new MenuItem { Header = pinned ? "Unpin from Dock" : "Pin to Dock" };
            miPin.Click += (_, _) =>
            {
                if (pinned) _app.Config.PinnedAppPaths.RemoveAll(x => x.Equals(exe, StringComparison.OrdinalIgnoreCase));
                else _app.Config.PinnedAppPaths.Add(exe);
                _app.Config.Save();
                RefreshBar();
            };
            ctx.Items.Add(miPin);
        }
        if (hwnd != IntPtr.Zero)
        {
            var miMin = new MenuItem { Header = "Minimize" };
            miMin.Click += (_, _) => ShowWindow(hwnd, SW_MINIMIZE);
            var miClose = new MenuItem { Header = "Close Window" };
            miClose.Click += (_, _) => PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            ctx.Items.Add(miMin);
            ctx.Items.Add(miClose);
        }
        btn.ContextMenu = ctx;
        return btn;
    }

    private void AnimateIconHover(Button btn, bool enter)
    {
        if (_app.Config.TaskbarHoverEffect == "off") return;
        double scale = enter ? (_app.Config.TaskbarHoverEffect == "magnify" ? 1.22 : 1.08) : 1.0;
        double lift = enter ? (_app.Config.TaskbarEdge == "top" ? 3 : -4) : 0;
        if (btn.RenderTransform is TransformGroup tg && tg.Children.Count == 2
            && tg.Children[0] is ScaleTransform st && tg.Children[1] is TranslateTransform tt)
        {
            var dur = TimeSpan.FromMilliseconds(140);
            st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(scale, dur));
            st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(scale, dur));
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(lift, dur));
        }
    }

    private static void SendWinKeyCombo(byte? secondKey)
    {
        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        if (secondKey.HasValue)
        {
            keybd_event(secondKey.Value, 0, 0, UIntPtr.Zero);
            keybd_event(secondKey.Value, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
        keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    private void OnWindowsStartClick(object s, RoutedEventArgs e) => SendWinKeyCombo(null);
    private void OnSearchClick(object s, RoutedEventArgs e) => SendWinKeyCombo(VK_S);
    private void OnNotificationCenterClick(object s, RoutedEventArgs e) => SendWinKeyCombo(VK_N);
    private void OnQuickSettingsClick(object s, RoutedEventArgs e)
    {
        if (_flyout.IsVisible) _flyout.Hide();
        else _flyout.ShowAnchored(_app.Config.TaskbarEdge == "top");
    }
}

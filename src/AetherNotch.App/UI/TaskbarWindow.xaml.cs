using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public partial class TaskbarWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int DWMWA_CLOAKED = 14;
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;
    private const uint WM_CLOSE = 0x0010;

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
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int val, int size);

    private readonly App _app;
    private readonly DispatcherTimer _refreshTimer;
    private readonly DispatcherTimer _hoverTimer;
    private bool _ready;
    private bool _autoHidden;
    private long _lastHoverTick;
    private double _shownTop;
    private double _hiddenTop;

    public TaskbarWindow(App app)
    {
        _app = app;
        InitializeComponent();
        Loaded += OnLoaded;

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1100) };
        _refreshTimer.Tick += (_, _) => PushDockState();
        _refreshTimer.Start();

        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _hoverTimer.Tick += (_, _) => CheckAutoHideHover();
        _hoverTimer.Start();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        GlassBackdrop.ApplyToolWindowStyle(this);
        ApplyConfig();
        try
        {
            string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Web.EnsureCoreWebView2Async(env);
            Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            Web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            Web.CoreWebView2.WebMessageReceived += OnWebMessage;
            Web.NavigateToString(TaskbarHtml.Content);
        }
        catch (Exception ex) { App.LogError("TaskbarWebView", ex); }
    }

    public void ApplyConfig()
    {
        var c = _app.Config;
        Width = Math.Min(920, SystemParameters.PrimaryScreenWidth - 40);
        Height = 96; // room for hover lift + floating tooltips
        Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2.0);
        _shownTop = c.TaskbarEdge == "top" ? 2 : SystemParameters.PrimaryScreenHeight - Height - 2;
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
        PushDockState();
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
            if (_autoHidden)
            {
                _autoHidden = false;
                IsHitTestVisible = true;
                AnimateDock(_shownTop, 1.0);
            }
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
        bool overDock = !_autoHidden && cx >= Left && cx <= Left + Width && cy >= _shownTop && cy <= _shownTop + Height;

        if (atEdge || overDock)
        {
            _lastHoverTick = Environment.TickCount64;
            if (_autoHidden)
            {
                _autoHidden = false;
                IsHitTestVisible = true;
                AnimateDock(_shownTop, 1.0);
            }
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
        var dur = TimeSpan.FromMilliseconds(210);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(targetOp, dur) { EasingFunction = ease });
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            var root = doc.RootElement;
            string cmd = root.GetProperty("cmd").GetString() ?? "";

            switch (cmd)
            {
                case "ready":
                    _ready = true;
                    PushDockState();
                    break;
                case "focus":
                    long hv = root.GetProperty("hwnd").GetInt64();
                    string exe = root.TryGetProperty("exe", out var exEl) ? (exEl.GetString() ?? "") : "";
                    if (hv != 0)
                    {
                        IntPtr target = new(hv);
                        if (IsIconic(target)) ShowWindow(target, SW_RESTORE);
                        SetForegroundWindow(target);
                    }
                    else if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                    }
                    break;
                case "volDelta":
                    int pid = root.GetProperty("pid").GetInt32();
                    double delta = root.GetProperty("delta").GetDouble();
                    if (pid > 0)
                    {
                        var cur = _app.AudioMixer.GetActiveSessions().FirstOrDefault(s => s.ProcessId == pid);
                        if (cur != null) _app.AudioMixer.SetAppVolume(pid, cur.Volume + (float)delta);
                    }
                    break;
                case "pinToggle":
                    string p = root.GetProperty("exe").GetString() ?? "";
                    if (!string.IsNullOrEmpty(p))
                    {
                        if (_app.Config.PinnedAppPaths.Any(x => x.Equals(p, StringComparison.OrdinalIgnoreCase)))
                            _app.Config.PinnedAppPaths.RemoveAll(x => x.Equals(p, StringComparison.OrdinalIgnoreCase));
                        else
                            _app.Config.PinnedAppPaths.Add(p);
                        _app.Config.Save();
                        PushDockState();
                    }
                    break;
                case "minimize":
                    long mhv = root.GetProperty("hwnd").GetInt64();
                    if (mhv != 0) ShowWindow(new IntPtr(mhv), SW_MINIMIZE);
                    break;
                case "closeApp":
                    long chv = root.GetProperty("hwnd").GetInt64();
                    if (chv != 0) PostMessage(new IntPtr(chv), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    break;
            }
        }
        catch { }
    }

    private void PushDockState()
    {
        if (!_ready || !IsVisible || Web.CoreWebView2 == null) return;
        try
        {
            IntPtr fg = GetForegroundWindow();
            uint selfPid = (uint)Environment.ProcessId;

            // Group running Windows app windows by exe path (or pid)
            var runningByKey = new Dictionary<string, (long hwnd, uint pid, string title, string exe, string icon, bool active, int count)>(StringComparer.OrdinalIgnoreCase);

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

                string? icon = WindowIconHelper.GetWindowIconBase64(hwnd);
                if (string.IsNullOrEmpty(icon)) return true; // Windows app icons only!

                string exe = WindowIconHelper.GetProcessExePath(pid) ?? "";
                string key = !string.IsNullOrEmpty(exe) ? exe : $"pid:{pid}";
                bool isActive = hwnd == fg;

                if (runningByKey.TryGetValue(key, out var ex))
                {
                    runningByKey[key] = (isActive ? hwnd.ToInt64() : ex.hwnd, pid, isActive ? title : ex.title, exe, icon, ex.active || isActive, ex.count + 1);
                }
                else
                {
                    runningByKey[key] = (hwnd.ToInt64(), pid, title, exe, icon, isActive, 1);
                }
                return true;
            }, IntPtr.Zero);

            var pinnedList = new List<object>();
            var pinnedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string exePath in _app.Config.PinnedAppPaths)
            {
                if (!File.Exists(exePath)) continue;
                pinnedSet.Add(exePath);
                bool isRun = runningByKey.TryGetValue(exePath, out var r);
                string? icon = isRun ? r.icon : WindowIconHelper.GetIconBase64FromExePath(exePath);
                if (string.IsNullOrEmpty(icon)) continue;
                pinnedList.Add(new
                {
                    hwnd = isRun ? r.hwnd : 0L,
                    pid = isRun ? (int)r.pid : 0,
                    title = isRun ? r.title : Path.GetFileNameWithoutExtension(exePath),
                    exe = exePath,
                    icon,
                    running = isRun,
                    active = isRun && r.active,
                    count = isRun ? r.count : 0,
                    pinned = true
                });
            }

            var runningList = runningByKey
                .Where(kv => !pinnedSet.Contains(kv.Key))
                .Take(14)
                .Select(kv => new
                {
                    hwnd = kv.Value.hwnd,
                    pid = (int)kv.Value.pid,
                    title = kv.Value.title,
                    exe = kv.Value.exe,
                    icon = kv.Value.icon,
                    running = true,
                    active = kv.Value.active,
                    count = kv.Value.count,
                    pinned = false
                }).ToList();

            var payload = new
            {
                accent = _app.ThemeManager.AccentHex,
                config = _app.Config,
                pinned = pinnedList,
                running = runningList
            };
            string json = JsonSerializer.Serialize(payload);
            _ = Web.CoreWebView2.ExecuteScriptAsync($"window.updateDock && window.updateDock({json});");
        }
        catch { }
    }
}

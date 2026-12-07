using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AetherNotch.App.Core;
using AetherNotch.App.Plugins;
using AetherNotch.App.Tools;
using WinForms = System.Windows.Forms;

namespace AetherNotch.App.UI;

public partial class NotchWindow : Window
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private const int WM_DEVICECHANGE = 0x0219;
    private const int DBT_DEVICEARRIVAL = 0x8000;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;

    [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern short GetKeyState(int nVirtKey);

    private readonly App _app;
    private readonly DispatcherTimer _stateTimer;
    private readonly DispatcherTimer _focusTimer;
    private readonly DispatcherTimer _bannerTimer;
    private readonly DispatcherTimer _hoverOpenTimer;
    private readonly DispatcherTimer _hoverCloseTimer;
    private GlobalHotkeyManager? _hotkeys;

    private bool _hovered;
    private bool _pinned;
    private bool _bannerActive;
    private bool _updatingVolumeUi;
    private bool _lastCaps;
    private bool _lastNum;
    private string _currentMode = "";

    private int _timerSec = 25 * 60;
    private int _timerTotal = 25 * 60;
    private bool _timerRunning;
    private readonly List<string> _shelfFiles = new();
    private int _activeTab;
    private long _lastWheelTick;

    private static readonly (string Title, string Sub)[] TabMeta =
    {
        ("Home", "Overview"),
        ("System & Audio", "Per-App Mixer & Outputs"),
        ("Media", "Now Playing"),
        ("Timers", "Pomodoro & Focus"),
        ("Clipboard", "Recent History"),
        ("File Shelf", "Parked Files"),
        ("Notes", "Auto-Saved Scratchpad"),
        ("Plugins", "Open Ecosystem")
    };

    public NotchWindow(App app)
    {
        _app = app;
        InitializeComponent();
        LoadNotes();
        Loaded += OnLoaded;
        Closed += OnClosed;

        _app.MediaService.MediaChanged += snap => Dispatcher.Invoke(() => UpdateMediaUi(snap));
        _app.PluginHost.PluginTileUpdated += (_, _) => Dispatcher.Invoke(RenderPluginTiles);

        _stateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _stateTimer.Tick += (_, _) => EvaluateState();
        _stateTimer.Start();

        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += (_, _) =>
        {
            if (!_timerRunning) return;
            if (_timerSec > 0) _timerSec--;
            else { _timerRunning = false; ShowBanner("Focus Complete!", "Take a short break", Color.FromRgb(52, 211, 153)); }
            SyncTimerUi();
        };
        _focusTimer.Start();

        _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2200) };
        _bannerTimer.Tick += (_, _) => { _bannerTimer.Stop(); _bannerActive = false; EvaluateState(); };

        _hoverOpenTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _hoverOpenTimer.Tick += (_, _) => { _hoverOpenTimer.Stop(); _hovered = true; SyncVolumeFromSystem(); EvaluateState(); };

        _hoverCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) };
        _hoverCloseTimer.Tick += (_, _) => { _hoverCloseTimer.Stop(); _hovered = false; EvaluateState(); };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        GlassBackdrop.ApplyToolWindowStyle(this);
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        AddClipboardFormatListener(hwnd);

        _lastCaps = (GetKeyState(0x14) & 1) != 0;
        _lastNum = (GetKeyState(0x90) & 1) != 0;

        _hotkeys = new GlobalHotkeyManager(hwnd);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x4E, TogglePinned);
        _hotkeys.Register(GlobalHotkeyManager.MOD_ALT, 0x20, () => _app.ToggleLauncher());
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x50, LaunchColorPicker);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x44, LaunchDrawOverlay);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x54, LaunchOcrCapture);

        SyncVolumeFromSystem();
        UpdateMediaUi(_app.MediaService.Current);
        ApplyLiveConfig();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _stateTimer.Stop();
        _focusTimer.Stop();
        _hotkeys?.Dispose();
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) RemoveClipboardFormatListener(hwnd);
    }

    public void ApplyLiveConfig()
    {
        var c = _app.Config;
        bool isLight = c.ThemePreset == "silver";
        byte alpha = (byte)Math.Clamp((int)Math.Round((double)c.ClosedOpacity * 2.55), 140, 252);
        RootShell.Background = new SolidColorBrush(isLight ? Color.FromArgb(alpha, 244, 244, 246) : Color.FromArgb(alpha, 9, 9, 11));

        Color borderCol = Color.FromArgb(36, 255, 255, 255);
        if (c.EdgeLightEnabled && !string.IsNullOrWhiteSpace(c.EdgeLightColor))
        {
            try { borderCol = (Color)ColorConverter.ConvertFromString(c.EdgeLightColor); borderCol.A = (byte)Math.Clamp(c.EdgeLightIntensity * 2, 60, 220); }
            catch { }
        }
        RootShell.BorderBrush = new SolidColorBrush(borderCol);
        RootShell.BorderThickness = new Thickness(c.OutlineEnabled ? Math.Clamp(c.OutlineWidth, 1, 3) : 0);

        // Eyes style
        Color eyeCol = c.EyesStyle switch
        {
            "jade" => Color.FromRgb(52, 211, 153),
            "classic" or "bubble" => Colors.White,
            _ => Color.FromRgb(245, 158, 11)
        };
        LeftEye.Background = RightEye.Background = new SolidColorBrush(eyeCol);

        _currentMode = "";
        EvaluateState();
    }

    private void TogglePinned()
    {
        _pinned = !_pinned;
        PinBtn.Style = (Style)FindResource(_pinned ? "DockTabActiveBtn" : "DockTabBtn");
        EvaluateState();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string txt = Clipboard.GetText();
                    _app.SystemServices.RecordClipboardText(txt);
                    RenderClipboardList();
                    ShowBanner("Copied to Clipboard", txt.Replace('\n', ' ').Trim(), _app.ThemeManager.Current.Accent);
                }
            }
            catch { }
        }
        else if (msg == WM_DEVICECHANGE)
        {
            int wp = wParam.ToInt32();
            if (wp == DBT_DEVICEARRIVAL) ShowBanner("USB Connected", "Hardware device attached", Color.FromRgb(52, 211, 153));
            else if (wp == DBT_DEVICEREMOVECOMPLETE) ShowBanner("USB Removed", "Hardware disconnected", Color.FromRgb(245, 158, 11));
        }
        return IntPtr.Zero;
    }

    private void ShowBanner(string title, string sub, Color dotColor)
    {
        if (!_app.Config.ShowEventsOverApps) return;
        BannerTitleText.Text = title;
        BannerSubText.Text = sub;
        BannerDot.Fill = new SolidColorBrush(dotColor);
        _bannerActive = true;
        _bannerTimer.Stop();
        _bannerTimer.Start();
        EvaluateState();
    }

    private void OnShellMouseEnter(object sender, MouseEventArgs e)
    {
        _hoverCloseTimer.Stop();
        if (_app.Config.OpensOn != "hover") return;
        int delay = Math.Clamp(_app.Config.HoverOpenDelayMs, 0, 800);
        if (delay <= 15) { _hovered = true; SyncVolumeFromSystem(); EvaluateState(); }
        else { _hoverOpenTimer.Interval = TimeSpan.FromMilliseconds(delay); _hoverOpenTimer.Start(); }
    }

    private void OnShellMouseLeave(object sender, MouseEventArgs e)
    {
        _hoverOpenTimer.Stop();
        int delay = Math.Clamp(_app.Config.CloseDelayMs, 40, 1200);
        _hoverCloseTimer.Interval = TimeSpan.FromMilliseconds(delay);
        _hoverCloseTimer.Start();
    }

    private void OnShellClick(object sender, MouseButtonEventArgs e)
    {
        if (_currentMode != "expanded")
        {
            _hovered = true;
            SyncVolumeFromSystem();
            EvaluateState();
        }
    }

    private void OnShellMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            _app.AudioMixer.SetMasterVolume(_app.AudioMixer.MasterVolume + (e.Delta > 0 ? 0.05f : -0.05f));
            SyncVolumeFromSystem();
            e.Handled = true;
            return;
        }
        if (_currentMode != "expanded" || !_app.Config.ScrollSwitchesTabs) return;
        long now = Environment.TickCount64;
        if (now - _lastWheelTick < 160) { e.Handled = true; return; }
        _lastWheelTick = now;
        int next = (_activeTab + (e.Delta < 0 ? 1 : -1) + 8) % 8;
        SetActiveTab(next);
        e.Handled = true;
    }

    private void EvaluateState()
    {
        bool caps = (GetKeyState(0x14) & 1) != 0;
        bool num = (GetKeyState(0x90) & 1) != 0;
        if (caps != _lastCaps) { _lastCaps = caps; ShowBanner(caps ? "Caps Lock ON" : "Caps Lock OFF", "Keyboard lock", caps ? Color.FromRgb(52, 211, 153) : Color.FromRgb(148, 163, 184)); }
        else if (num != _lastNum) { _lastNum = num; ShowBanner(num ? "Num Lock ON" : "Num Lock OFF", "Keyboard lock", num ? Color.FromRgb(52, 211, 153) : Color.FromRgb(148, 163, 184)); }

        var c = _app.Config;
        string fmt = c.TimeFormat == "24h" ? "HH:mm" : "h:mm tt";
        string nowStr = DateTime.Now.ToString(fmt);
        int bat = (int)Math.Round((double)Math.Clamp(WinForms.SystemInformation.PowerStatus.BatteryLifePercent * 100f, 0f, 100f));

        CompactClockText.Text = _timerRunning ? $"{_timerSec / 60:D2}:{_timerSec % 60:D2}" : nowStr;
        CompactBatText.Text = c.ShowClosedBattery ? $"{bat}%" : "";
        RestingBatText.Text = c.ShowClosedBattery ? $"{bat}%" : "";
        HubBatText.Text = $"{bat}%";
        HomeBatText.Text = $"{bat}%";

        var stats = _app.Telemetry.Sample();
        HomeCpuText.Text = $"{Math.Round((double)stats.CpuPercent)}%";
        HomeRamText.Text = $"{Math.Round((double)stats.RamPercent)}%";

        bool mic = c.ShowClosedPrivacy && SystemServices.IsPrivacyDeviceInUse("microphone");
        bool cam = c.ShowClosedPrivacy && SystemServices.IsPrivacyDeviceInUse("webcam");
        CompactMicDot.Visibility = RestingMicDot.Visibility = mic ? Visibility.Visible : Visibility.Collapsed;
        CompactCamDot.Visibility = RestingCamDot.Visibility = cam ? Visibility.Visible : Visibility.Collapsed;

        EyesPanel.Visibility = c.EnableEyes ? Visibility.Visible : Visibility.Collapsed;
        RestingInfoPanel.Visibility = c.EnableEyes ? Visibility.Collapsed : Visibility.Visible;
        if (!c.EnableEyes)
        {
            var snap = _app.MediaService.Current;
            if (c.ShowClosedNowPlaying && snap.HasSession) RestingLeftText.Text = snap.Title;
            else RestingLeftText.Text = (c.EnableCatPet ? "🐱 " : "") + (c.ShowClosedTime ? nowStr : "AetherNotch") + (c.ShowClosedDate ? $" • {DateTime.Now:ddd d}" : "");
        }

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var mon = _app.WindowMonitor.Evaluate(hwnd, _hovered, _pinned,
            shrinkOnMaximized: c.VisibilityMode == "smart",
            expandOnDesktop: false,
            hideOnFullscreen: c.HideOnFullscreen);

        if (mon == NotchDisplayState.HiddenFullscreen || (c.VisibilityMode == "hidden" && !_pinned))
        {
            if (IsVisible) Hide();
            return;
        }
        if (c.EnableDynamicIsland && !IsVisible) Show();

        string mode = (_hovered || _pinned)
            ? "expanded"
            : _bannerActive
                ? "banner"
                : c.VisibilityMode == "minimal"
                    ? "arrow"
                    : (mon == NotchDisplayState.CompactNotch ? (c.MaximizedBehavior == "arrow" ? "arrow" : "compact") : "resting");

        if (mode == _currentMode) return;
        _currentMode = mode;

        ArrowView.Visibility = mode == "arrow" ? Visibility.Visible : Visibility.Collapsed;
        CompactView.Visibility = mode == "compact" ? Visibility.Visible : Visibility.Collapsed;
        RestingView.Visibility = mode == "resting" ? Visibility.Visible : Visibility.Collapsed;
        BannerView.Visibility = mode == "banner" ? Visibility.Visible : Visibility.Collapsed;
        HubView.Visibility = mode == "expanded" ? Visibility.Visible : Visibility.Collapsed;

        bool isIsland = c.NotchStyle == "island";
        double topOff = isIsland ? 8 : 0;
        double scale = Math.Clamp(c.NotchSizePercent / 100.0, 0.75, 1.3);

        switch (mode)
        {
            case "arrow":
                AnimateShell(100, 30, 0, new CornerRadius(0, 0, 10, 10));
                break;
            case "compact":
                AnimateShell(Math.Round(196 * scale), 38, isIsland ? 4 : 0, isIsland ? new CornerRadius(14) : new CornerRadius(0, 0, 14, 14));
                break;
            case "banner":
                AnimateShell(356, 62, topOff, isIsland ? new CornerRadius(20) : new CornerRadius(0, 0, 18, 18));
                break;
            case "expanded":
                AnimateShell(690, 368, topOff, isIsland ? new CornerRadius(24) : new CornerRadius(0, 0, 24, 24));
                break;
            default:
                AnimateShell(Math.Round(304 * scale), 48, topOff, isIsland ? new CornerRadius(18) : new CornerRadius(0, 0, 16, 16));
                break;
        }
    }

    private void AnimateShell(double targetW, double targetH, double targetTop, CornerRadius radius)
    {
        RootShell.CornerRadius = radius;
        double targetLeft = Math.Round((SystemParameters.PrimaryScreenWidth - targetW) / 2.0);
        var dur = TimeSpan.FromMilliseconds(210);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(WidthProperty, new DoubleAnimation(targetW, dur) { EasingFunction = ease });
        BeginAnimation(HeightProperty, new DoubleAnimation(targetH, dur) { EasingFunction = ease });
        BeginAnimation(LeftProperty, new DoubleAnimation(targetLeft, dur) { EasingFunction = ease });
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
    }

    private void SetActiveTab(int idx)
    {
        _activeTab = idx;
        HeaderTitle.Text = TabMeta[idx].Title;
        HeaderSub.Text = "  •  " + TabMeta[idx].Sub;

        UIElement[] panes = { PaneHome, PaneSystem, PaneMedia, PaneTimers, PaneClipboard, PaneFiles, PaneNotes, PanePlugins };
        Button[] btns = { DockBtn0, DockBtn1, DockBtn2, DockBtn3, DockBtn4, DockBtn5, DockBtn6, DockBtn7 };
        for (int i = 0; i < panes.Length; i++)
        {
            panes[i].Visibility = i == idx ? Visibility.Visible : Visibility.Collapsed;
            btns[i].Style = (Style)FindResource(i == idx ? "DockTabActiveBtn" : "DockTabBtn");
        }
        if (idx == 1) RefreshMixerUi();
        if (idx == 4) RenderClipboardList();
        if (idx == 5) RenderFilesList();
        if (idx == 7) RenderPluginTiles();
    }

    private void OnDockTab0(object s, RoutedEventArgs e) => SetActiveTab(0);
    private void OnDockTab1(object s, RoutedEventArgs e) => SetActiveTab(1);
    private void OnDockTab2(object s, RoutedEventArgs e) => SetActiveTab(2);
    private void OnDockTab3(object s, RoutedEventArgs e) => SetActiveTab(3);
    private void OnDockTab4(object s, RoutedEventArgs e) => SetActiveTab(4);
    private void OnDockTab5(object s, RoutedEventArgs e) => SetActiveTab(5);
    private void OnDockTab6(object s, RoutedEventArgs e) => SetActiveTab(6);
    private void OnDockTab7(object s, RoutedEventArgs e) => SetActiveTab(7);
    private void OnOpenClipTabClick(object s, RoutedEventArgs e) => SetActiveTab(4);
    private void OnOpenSystemTabClick(object s, RoutedEventArgs e) => SetActiveTab(1);
    private void OnPinClick(object s, RoutedEventArgs e) => TogglePinned();
    private void OnOpenSettingsClick(object s, RoutedEventArgs e) => _app.ShowControlCenter();
    private void OnCloseHubClick(object s, RoutedEventArgs e) { _pinned = false; _hovered = false; EvaluateState(); }

    // ---- Media & Audio ----
    private void UpdateMediaUi(MediaSnapshot snap)
    {
        MediaArtImg.Source = snap.AlbumArt;
        HomeMediaTitle.Text = snap.HasSession ? snap.Title : "No media playing";
        HomeMediaArtist.Text = snap.HasSession ? (string.IsNullOrWhiteSpace(snap.Artist) ? "Now Playing" : snap.Artist) : "Spotify, YouTube...";
        MediaTitleBig.Text = snap.HasSession ? snap.Title : "Nothing Playing";
        MediaArtistBig.Text = snap.HasSession ? (string.IsNullOrWhiteSpace(snap.Artist) ? "Now Playing" : snap.Artist) : "Play Spotify, YouTube, or any media app";
        MediaLyricBig.Text = snap.LyricLine ?? "";
        HomePlayBtn.Content = snap.IsPlaying ? "\uE769" : "\uE768";
        MediaPlayBigBtn.Content = snap.IsPlaying ? "⏸ Pause" : "▶ Play";
    }

    private async void OnPrevClick(object s, RoutedEventArgs e) => await _app.MediaService.PreviousAsync();
    private async void OnPlayPauseClick(object s, RoutedEventArgs e) => await _app.MediaService.TogglePlayPauseAsync();
    private async void OnNextClick(object s, RoutedEventArgs e) => await _app.MediaService.NextAsync();

    private void SyncVolumeFromSystem()
    {
        _updatingVolumeUi = true;
        int pct = (int)Math.Round((double)_app.AudioMixer.MasterVolume * 100.0);
        HomeVolSlider.Value = pct;
        HomeVolPct.Text = _app.AudioMixer.IsMuted ? "Muted" : $"{pct}%";
        HomeMuteBtn.Content = _app.AudioMixer.IsMuted ? "Unmute" : "Mute";
        _updatingVolumeUi = false;
    }

    private void OnMasterVolumeChanged(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingVolumeUi || _app == null || HomeVolPct == null) return;
        int pct = (int)Math.Round(e.NewValue);
        HomeVolPct.Text = $"{pct}%";
        _app.AudioMixer.SetMasterVolume(pct / 100f);
    }
    private void OnMuteClick(object s, RoutedEventArgs e) { _app.AudioMixer.ToggleMute(); SyncVolumeFromSystem(); }
    private void OnRefreshMixerClick(object s, RoutedEventArgs e) => RefreshMixerUi();

    private void RefreshMixerUi()
    {
        AppMixerList.Children.Clear();
        var sessions = _app.AudioMixer.GetActiveSessions();
        if (sessions.Count == 0)
        {
            AppMixerList.Children.Add(new TextBlock { Text = "No active audio apps right now", Foreground = new SolidColorBrush(Color.FromRgb(139, 143, 156)), FontSize = 11 });
        }
        else
        {
            foreach (var sess in sessions)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 7) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var lbl = new TextBlock { Text = sess.DisplayName, Foreground = Brushes.White, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                var sld = new Slider { Minimum = 0, Maximum = 100, Value = Math.Round((double)sess.Volume * 100.0), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                int pid = sess.ProcessId;
                sld.ValueChanged += (_, ev) => _app.AudioMixer.SetAppVolume(pid, (float)(ev.NewValue / 100.0));
                Grid.SetColumn(lbl, 0); Grid.SetColumn(sld, 1);
                row.Children.Add(lbl); row.Children.Add(sld);
                AppMixerList.Children.Add(row);
            }
        }

        OutputDeviceList.Children.Clear();
        foreach (var dev in _app.AudioMixer.GetOutputDevices())
        {
            var btn = new Button
            {
                Content = (dev.IsDefault ? "● " : "") + dev.FriendlyName,
                Style = (Style)FindResource(dev.IsDefault ? "WhitePillBtn" : "PillBtn"),
                Margin = new Thickness(0, 0, 0, 6),
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            string id = dev.Id;
            btn.Click += (_, _) => { _app.AudioMixer.SetDefaultOutputDevice(id); RefreshMixerUi(); };
            OutputDeviceList.Children.Add(btn);
        }
    }

    // ---- Timer ----
    private void SyncTimerUi()
    {
        string s = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}";
        HomeTimerText.Text = TimerBigText.Text = s;
        HomeTimerBtn.Content = TimerBigBtn.Content = _timerRunning ? "Pause" : "Start";
    }
    private void OnTimerToggleClick(object s, RoutedEventArgs e) { _timerRunning = !_timerRunning; SyncTimerUi(); }
    private void OnTimerResetClick(object s, RoutedEventArgs e) { _timerRunning = false; _timerSec = _timerTotal; SyncTimerUi(); }
    private void SetPreset(int m) { _timerRunning = false; _timerTotal = _timerSec = m * 60; SyncTimerUi(); }
    private void OnPreset25Click(object s, RoutedEventArgs e) => SetPreset(25);
    private void OnPreset5Click(object s, RoutedEventArgs e) => SetPreset(5);
    private void OnPreset15Click(object s, RoutedEventArgs e) => SetPreset(15);
    private void OnPreset45Click(object s, RoutedEventArgs e) => SetPreset(45);

    // ---- Clipboard, Files, Notes, Plugins & Tools ----
    private void RenderClipboardList()
    {
        var list = _app.SystemServices.ClipboardHistory;
        HomeClipLatest.Text = list.Count > 0 ? list[0] : "Copy text anywhere to save here";
        ClipboardList.Children.Clear();
        foreach (string item in list.Take(12))
        {
            string full = item;
            var btn = new Button
            {
                Content = item.Replace('\n', ' ').Trim(),
                Style = (Style)FindResource("PillBtn"),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 5)
            };
            btn.Click += (_, _) => { Clipboard.SetText(full); ShowBanner("Copied", full, _app.ThemeManager.Current.Accent); };
            ClipboardList.Children.Add(btn);
        }
    }

    private void OnFilesDropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            foreach (string f in files) if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f);
            RenderFilesList();
            ShowBanner("Added to File Shelf", $"{files.Length} file(s) parked", _app.ThemeManager.Current.Accent);
        }
    }
    private void OnBrowseFilesClick(object s, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Add files to AetherNotch Shelf" };
        if (dlg.ShowDialog() == true) { foreach (string f in dlg.FileNames) if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f); RenderFilesList(); }
    }
    private void OnClearFilesClick(object s, RoutedEventArgs e) { _shelfFiles.Clear(); RenderFilesList(); }
    private void RenderFilesList()
    {
        FilesList.Children.Clear();
        if (_shelfFiles.Count == 0) { FilesList.Children.Add(new TextBlock { Text = "Shelf is empty — drag files onto the island or click Browse", Foreground = new SolidColorBrush(Color.FromRgb(139, 143, 156)), FontSize = 11 }); return; }
        foreach (string f in _shelfFiles)
        {
            string path = f;
            var btn = new Button { Content = "📄 " + Path.GetFileName(f), Style = (Style)FindResource("PillBtn"), HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 5) };
            btn.Click += (_, _) => { if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); };
            FilesList.Children.Add(btn);
        }
    }

    private static string NotesPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "notes.md");
    private void LoadNotes() { try { if (File.Exists(NotesPath)) NotesBox.Text = File.ReadAllText(NotesPath); } catch { } }
    private void OnNotesChanged(object s, TextChangedEventArgs e) { try { Directory.CreateDirectory(Path.GetDirectoryName(NotesPath)!); File.WriteAllText(NotesPath, NotesBox.Text); } catch { } }

    private void RenderPluginTiles()
    {
        PluginTilesPanel.Children.Clear();
        var tiles = _app.PluginHost.GetTilesSnapshot();
        if (tiles.Count == 0) { PluginTilesPanel.Children.Add(new TextBlock { Text = "No active plugin tiles. Open Settings → Plugins to install.", Foreground = new SolidColorBrush(Color.FromRgb(139, 143, 156)), FontSize = 11 }); return; }
        foreach (var kv in tiles)
        {
            string pid = kv.Key;
            PluginTilesPanel.Children.Add(new Border
            {
                Style = (Style)FindResource("ObsCard"),
                Margin = new Thickness(0, 0, 8, 8),
                Child = DeclarativeUiRenderer.Render(kv.Value, (evId, kind, val) => _app.PluginHost.SendMessage(pid, new { type = "event", id = evId, kind, value = val }))
            });
        }
    }

    private void LaunchColorPicker() => new ColorPickerWindow((hex, col) => { _app.SystemServices.RecordClipboardText(hex); RenderClipboardList(); ShowBanner($"Color {hex}", "Copied to clipboard", col); }).Show();
    private void LaunchDrawOverlay() => new DrawOverlayWindow(_app.ThemeManager.Current.Accent).Show();
    private void LaunchOcrCapture() => new OcrCaptureWindow(txt => { _app.SystemServices.RecordClipboardText(txt); RenderClipboardList(); ShowBanner("OCR Extracted", txt.Replace('\n', ' '), _app.ThemeManager.Current.Accent); }).Show();
    private void OnColorPickerClick(object s, RoutedEventArgs e) => LaunchColorPicker();
    private void OnDrawClick(object s, RoutedEventArgs e) => LaunchDrawOverlay();
    private void OnOcrClick(object s, RoutedEventArgs e) => LaunchOcrCapture();
    private void OnCoffeeClick(object s, RoutedEventArgs e)
    {
        bool next = !_app.SystemServices.CoffeeEnabled;
        _app.SystemServices.SetCoffeeMode(next);
        CoffeeBtn.Style = (Style)FindResource(next ? "WhitePillBtn" : "PillBtn");
        ShowBanner(next ? "Coffee ON" : "Coffee OFF", next ? "PC stays awake" : "Normal sleep", Color.FromRgb(245, 158, 11));
    }
    private void OnVoiceMemoClick(object s, RoutedEventArgs e)
    {
        string msg = _app.VoiceMemo.ToggleRecording();
        MemoBtn.Content = _app.VoiceMemo.IsRecording ? "⏹ Stop" : "Memo";
        ShowBanner(_app.VoiceMemo.IsRecording ? "Recording Memo" : "Memo Saved", msg, _app.VoiceMemo.IsRecording ? Color.FromRgb(239, 68, 68) : Color.FromRgb(52, 211, 153));
    }
}

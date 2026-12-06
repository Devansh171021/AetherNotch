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

    private int _timerSec = 25 * 60;
    private bool _timerRunning;
    private readonly List<string> _shelfFiles = new();

    private string _calcDisplay = "0";
    private double _calcAccum;
    private string? _calcOp;
    private bool _calcReset = true;

    private NotchDisplayState _currentState = NotchDisplayState.IdlePill;
    private int _activeTabIdx;
    private long _lastWheelSwitchTick;
    private static readonly int[] TabOrder = { 0, 4, 1, 2, 5, 3 }; // Hub -> Mixer -> Calc -> Taskbar -> Plugins -> Style

    public NotchWindow(App app)
    {
        _app = app;
        InitializeComponent();
        BuildCalculatorButtons();
        LoadNotes();
        Loaded += OnLoaded;
        Closed += OnClosed;

        _app.MediaService.MediaChanged += snap => Dispatcher.Invoke(() => UpdateMediaUi(snap));
        _app.PluginHost.PluginTileUpdated += (_, _) => Dispatcher.Invoke(RenderPluginTiles);

        _stateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) };
        _stateTimer.Tick += (_, _) => EvaluateState();
        _stateTimer.Start();

        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += (_, _) =>
        {
            if (!_timerRunning) return;
            if (_timerSec > 0) _timerSec--;
            else { _timerRunning = false; ShowBanner("Focus Session Complete!", "Take a short break", Color.FromRgb(52, 211, 153)); }
            TimerText.Text = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}";
            TimerStartBtn.Content = _timerRunning ? "Pause" : "Start";
        };
        _focusTimer.Start();

        _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2100) };
        _bannerTimer.Tick += (_, _) => { _bannerTimer.Stop(); _bannerActive = false; EvaluateState(); };

        _hoverOpenTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _hoverOpenTimer.Tick += (_, _) => { _hoverOpenTimer.Stop(); _hovered = true; SyncVolumeFromSystem(); EvaluateState(); };

        _hoverCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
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
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x4E, () => { _pinned = !_pinned; PinBtn.Content = _pinned ? "Pinned" : "Pin"; EvaluateState(); });
        _hotkeys.Register(GlobalHotkeyManager.MOD_ALT, 0x20, () => _app.ToggleLauncher());
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x50, LaunchColorPicker);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x44, LaunchDrawOverlay);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x54, LaunchOcrCapture);

        SyncVolumeFromSystem();
        CenterTop(10);
        UpdateMediaUi(_app.MediaService.Current);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _hotkeys?.Dispose();
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) RemoveClipboardFormatListener(hwnd);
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
            if (wp == DBT_DEVICEARRIVAL) ShowBanner("USB Device Connected", "New hardware detected", Color.FromRgb(52, 211, 153));
            else if (wp == DBT_DEVICEREMOVECOMPLETE) ShowBanner("USB Device Removed", "Hardware disconnected", Color.FromRgb(245, 158, 11));
        }
        return IntPtr.Zero;
    }

    private void ShowBanner(string title, string sub, Color badgeColor)
    {
        if (!_app.Config.ShowSystemHud) return;
        BannerTitleText.Text = title;
        BannerSubText.Text = sub;
        BannerBadgeDot.Fill = new SolidColorBrush(badgeColor);
        _bannerActive = true;
        _bannerTimer.Stop();
        _bannerTimer.Start();
        EvaluateState();
    }

    private void SyncVolumeFromSystem()
    {
        _updatingVolumeUi = true;
        int pct = (int)Math.Round(_app.AudioMixer.MasterVolume * 100);
        VolumeSlider.Value = pct;
        VolumePctText.Text = _app.AudioMixer.IsMuted ? "Mute" : $"{pct}%";
        MuteBtn.Content = _app.AudioMixer.IsMuted ? "\uE74F" : "\uE767";
        _updatingVolumeUi = false;
    }

    private void OnShellMouseEnter(object sender, MouseEventArgs e)
    {
        _hoverCloseTimer.Stop();
        if (!_app.Config.HoverToOpen) return;
        int delay = Math.Clamp(_app.Config.HoverOpenDelayMs, 0, 1000);
        if (delay <= 10) { _hovered = true; SyncVolumeFromSystem(); EvaluateState(); }
        else { _hoverOpenTimer.Interval = TimeSpan.FromMilliseconds(delay); _hoverOpenTimer.Start(); }
    }

    private void OnShellMouseLeave(object sender, MouseEventArgs e)
    {
        _hoverOpenTimer.Stop();
        if (!_app.Config.AutoCloseOnLeave) return;
        int delay = Math.Clamp(_app.Config.CloseDelayMs, 0, 1500);
        if (delay <= 10) { _hovered = false; EvaluateState(); }
        else { _hoverCloseTimer.Interval = TimeSpan.FromMilliseconds(delay); _hoverCloseTimer.Start(); }
    }

    public void ApplyLiveConfig()
    {
        _currentState = (NotchDisplayState)(-1);
        EvaluateState();
    }

    private void OnShellMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            _app.AudioMixer.SetMasterVolume(_app.AudioMixer.MasterVolume + (e.Delta > 0 ? 0.04f : -0.04f));
            SyncVolumeFromSystem();
            e.Handled = true;
            return;
        }
        if (_currentState != NotchDisplayState.ExpandedHub || !_app.Config.ScrollSwitchesTabs) return;

        long now = Environment.TickCount64;
        if (now - _lastWheelSwitchTick < 180) { e.Handled = true; return; }
        _lastWheelSwitchTick = now;

        int pos = Array.IndexOf(TabOrder, _activeTabIdx);
        if (pos < 0) pos = 0;
        int nextPos = (pos + (e.Delta < 0 ? 1 : -1) + TabOrder.Length) % TabOrder.Length;
        SetActiveTab(TabOrder[nextPos]);
        e.Handled = true;
    }

    private void EvaluateState()
    {
        bool caps = (GetKeyState(0x14) & 1) != 0;
        bool num = (GetKeyState(0x90) & 1) != 0;
        if (caps != _lastCaps) { _lastCaps = caps; ShowBanner(caps ? "CAPS LOCK ON" : "CAPS LOCK OFF", "Keyboard lock toggled", caps ? Color.FromRgb(52, 211, 153) : Color.FromRgb(148, 163, 184)); }
        else if (num != _lastNum) { _lastNum = num; ShowBanner(num ? "NUM LOCK ON" : "NUM LOCK OFF", "Keyboard lock toggled", num ? Color.FromRgb(52, 211, 153) : Color.FromRgb(148, 163, 184)); }

        string now = DateTime.Now.ToString("HH:mm");
        CompactClockText.Text = _timerRunning ? $"{_timerSec / 60:D2}:{_timerSec % 60:D2}" : now;
        IdleClockText.Text = now;
        HubClockText.Text = now;

        bool mic = _app.Config.ShowPrivacyDots && SystemServices.IsPrivacyDeviceInUse("microphone");
        bool cam = _app.Config.ShowPrivacyDots && SystemServices.IsPrivacyDeviceInUse("webcam");
        CompactRecDot.Visibility = _app.VoiceMemo.IsRecording ? Visibility.Visible : Visibility.Collapsed;
        CompactMicDot.Visibility = IdleMicDot.Visibility = HubMicDot.Visibility = mic ? Visibility.Visible : Visibility.Collapsed;
        CompactCamDot.Visibility = IdleCamDot.Visibility = HubCamDot.Visibility = cam ? Visibility.Visible : Visibility.Collapsed;

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var next = _app.WindowMonitor.Evaluate(hwnd, _hovered, _pinned, shrinkOnMaximized: _app.Config.ShrinkOnMaximized, expandOnDesktop: _app.Config.ExpandOnDesktop, hideOnFullscreen: _app.Config.HideOnFullscreen);
        HubStatusText.Text = _app.WindowMonitor.IsOnDesktop ? " • Desktop" : (_pinned ? " • Pinned" : " • Active");

        if (_bannerActive && next != NotchDisplayState.HiddenFullscreen)
        {
            CompactView.Visibility = IdleView.Visibility = HubView.Visibility = Visibility.Collapsed;
            BannerView.Visibility = Visibility.Visible;
            AnimateShell(316, 48, 10, new CornerRadius(22));
            _currentState = NotchDisplayState.IdlePill;
            return;
        }

        BannerView.Visibility = Visibility.Collapsed;
        if (next == _currentState && (CompactView.Visibility == Visibility.Visible || IdleView.Visibility == Visibility.Visible || HubView.Visibility == Visibility.Visible))
            return;
        _currentState = next;

        if (next == NotchDisplayState.HiddenFullscreen) { Hide(); return; }
        if (!IsVisible) Show();

        CompactView.Visibility = next == NotchDisplayState.CompactNotch ? Visibility.Visible : Visibility.Collapsed;
        IdleView.Visibility = next == NotchDisplayState.IdlePill ? Visibility.Visible : Visibility.Collapsed;
        HubView.Visibility = next == NotchDisplayState.ExpandedHub ? Visibility.Visible : Visibility.Collapsed;

        switch (next)
        {
            case NotchDisplayState.CompactNotch:
                if (_app.Config.CompactNotchShape == "slim") AnimateShell(180, 14, 0, new CornerRadius(0, 0, 8, 8));
                else if (_app.Config.CompactNotchShape == "mini") AnimateShell(128, 20, 4, new CornerRadius(10));
                else if (_app.Config.CompactNotchShape == "trapezoid") AnimateShell(152, 22, 0, new CornerRadius(0, 0, 14, 14));
                else AnimateShell(136, 22, 0, new CornerRadius(0, 0, 12, 12));
                break;
            case NotchDisplayState.ExpandedHub:
                AnimateShell(_app.Config.NotchHubWidth, _app.Config.NotchHubHeight, _app.Config.NotchTopMargin, new CornerRadius(_app.Config.NotchCornerRadius));
                break;
            default:
                AnimateShell(_app.Config.NotchPillWidth, _app.Config.NotchPillHeight, _app.Config.NotchTopMargin, new CornerRadius(Math.Min(_app.Config.NotchCornerRadius, _app.Config.NotchPillHeight / 2.0)));
                break;
        }
    }

    private void UpdateMediaUi(MediaSnapshot snap)
    {
        AlbumArtImg.Source = snap.AlbumArt;
        MediaLyricText.Text = snap.LyricLine ?? "";
        if (snap.HasSession)
        {
            IdleTrackText.Text = snap.Title;
            MediaTitleText.Text = snap.Title;
            MediaArtistText.Text = string.IsNullOrWhiteSpace(snap.Artist) ? "Now Playing" : snap.Artist;
            PlayPauseBtn.Content = snap.IsPlaying ? "\uE769" : "\uE768";
        }
        else
        {
            IdleTrackText.Text = "AetherNotch";
            MediaTitleText.Text = "No media playing";
            MediaArtistText.Text = "Play Spotify, YouTube, or any media app";
            PlayPauseBtn.Content = "\uE768";
        }
    }

    private void AnimateShell(double targetW, double targetH, double targetTop, CornerRadius radius)
    {
        RootShell.CornerRadius = radius;
        double targetLeft = (SystemParameters.PrimaryScreenWidth - targetW) / 2.0;
        double speed = Math.Clamp(_app.Config.AnimationSpeed / 100.0, 0.5, 2.0);
        bool reduced = _app.Config.MotionStyle == "reduced";
        var dur = TimeSpan.FromMilliseconds(reduced ? 1 : Math.Round(230 / speed));
        IEasingFunction ease = _app.Config.MotionStyle switch
        {
            "bouncy" => new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.42 },
            "spring" => new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.22 },
            _ => new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(WidthProperty, new DoubleAnimation(targetW, dur) { EasingFunction = ease });
        BeginAnimation(HeightProperty, new DoubleAnimation(targetH, dur) { EasingFunction = ease });
        BeginAnimation(LeftProperty, new DoubleAnimation(targetLeft, dur) { EasingFunction = ease });
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
    }

    private void CenterTop(double top) { Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0; Top = top; }

    // ---- Tabs ----
    private void SetActiveTab(int idx)
    {
        _activeTabIdx = idx;
        BentoGridPane.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
        CalcPane.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
        TaskbarPane.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;
        SettingsPane.Visibility = idx == 3 ? Visibility.Visible : Visibility.Collapsed;
        MixerPane.Visibility = idx == 4 ? Visibility.Visible : Visibility.Collapsed;
        PluginsPane.Visibility = idx == 5 ? Visibility.Visible : Visibility.Collapsed;
        TabBentoBtn.Style = (Style)FindResource(idx == 0 ? "AccentBtn" : "GlassBtn");
        TabCalcBtn.Style = (Style)FindResource(idx == 1 ? "AccentBtn" : "GlassBtn");
        TabTaskbarBtn.Style = (Style)FindResource(idx == 2 ? "AccentBtn" : "GlassBtn");
        TabSettingsBtn.Style = (Style)FindResource(idx == 3 ? "AccentBtn" : "GlassBtn");
        TabMixerBtn.Style = (Style)FindResource(idx == 4 ? "AccentBtn" : "GlassBtn");
        TabPluginsBtn.Style = (Style)FindResource(idx == 5 ? "AccentBtn" : "GlassBtn");
        if (idx == 5) RenderPluginTiles();
        if (idx == 4) RefreshMixerUi();
    }
    private void OnTabBentoClick(object s, RoutedEventArgs e) => SetActiveTab(0);
    private void OnTabCalcClick(object s, RoutedEventArgs e) => SetActiveTab(1);
    private void OnTabTaskbarClick(object s, RoutedEventArgs e) => SetActiveTab(2);
    private void OnTabSettingsClick(object s, RoutedEventArgs e) => SetActiveTab(3);
    private void OnTabMixerClick(object s, RoutedEventArgs e) => SetActiveTab(4);
    private void OnTabPluginsClick(object s, RoutedEventArgs e) => SetActiveTab(5);

    private void RenderPluginTiles()
    {
        PluginTilesPanel.Children.Clear();
        var tiles = _app.PluginHost.GetTilesSnapshot();
        if (tiles.Count == 0)
        {
            PluginTilesPanel.Children.Add(new TextBlock
            {
                Text = "No active plugin tiles yet. Open Control Center → Plugins to install from the GitHub Registry.",
                Foreground = (Brush)FindResource("IslandMutedBrush"),
                FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6)
            });
            return;
        }
        foreach (var kv in tiles)
        {
            string pid = kv.Key;
            var card = new Border
            {
                Style = (Style)FindResource("BentoCard"),
                Margin = new Thickness(0, 0, 8, 8),
                Child = DeclarativeUiRenderer.Render(kv.Value, (evId, kind, val) =>
                    _app.PluginHost.SendMessage(pid, new { type = "event", id = evId, kind, value = val }))
            };
            PluginTilesPanel.Children.Add(card);
        }
    }
    private void OnRefreshMixerClick(object s, RoutedEventArgs e) => RefreshMixerUi();

    private void RefreshMixerUi()
    {
        AppMixerList.Children.Clear();
        var sessions = _app.AudioMixer.GetActiveSessions();
        if (sessions.Count == 0)
        {
            AppMixerList.Children.Add(new TextBlock { Text = "No active audio apps", Foreground = (Brush)FindResource("IslandMutedBrush"), FontSize = 11 });
        }
        else
        {
            foreach (var sess in sessions)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var lbl = new TextBlock { Text = sess.DisplayName, Foreground = (Brush)FindResource("IslandTextBrush"), FontSize = 11, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                var sld = new Slider { Minimum = 0, Maximum = 100, Value = Math.Round(sess.Volume * 100), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
                int pid = sess.ProcessId;
                sld.ValueChanged += (_, ev) => _app.AudioMixer.SetAppVolume(pid, (float)(ev.NewValue / 100.0));

                var muteB = new Button { FontFamily = new FontFamily("Segoe Fluent Icons"), Content = sess.IsMuted ? "\uE74F" : "\uE767", Style = (Style)FindResource("GlassBtn"), Width = 24, Height = 22 };
                muteB.Click += (_, _) => { _app.AudioMixer.ToggleAppMute(pid); RefreshMixerUi(); };

                Grid.SetColumn(lbl, 0); Grid.SetColumn(sld, 1); Grid.SetColumn(muteB, 2);
                row.Children.Add(lbl); row.Children.Add(sld); row.Children.Add(muteB);
                AppMixerList.Children.Add(row);
            }
        }

        OutputDeviceList.Children.Clear();
        foreach (var dev in _app.AudioMixer.GetOutputDevices())
        {
            var btn = new Button
            {
                Content = dev.FriendlyName,
                Style = (Style)FindResource(dev.IsDefault ? "AccentBtn" : "GlassBtn"),
                Margin = new Thickness(0, 0, 0, 5),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 10.5
            };
            string devId = dev.Id;
            btn.Click += (_, _) => { _app.AudioMixer.SetDefaultOutputDevice(devId); RefreshMixerUi(); ShowBanner("Audio Output Switched", dev.FriendlyName, _app.ThemeManager.Current.Accent); };
            OutputDeviceList.Children.Add(btn);
        }
    }
    private void OnPinClick(object s, RoutedEventArgs e) { _pinned = !_pinned; PinBtn.Content = _pinned ? "Pinned" : "Pin"; EvaluateState(); }
    private void OnOpenControlCenterClick(object s, RoutedEventArgs e) => _app.ShowControlCenter();

    // ---- Media & Real Core Audio Volume ----
    private async void OnPrevClick(object s, RoutedEventArgs e) => await _app.MediaService.PreviousAsync();
    private async void OnPlayPauseClick(object s, RoutedEventArgs e) => await _app.MediaService.TogglePlayPauseAsync();
    private async void OnNextClick(object s, RoutedEventArgs e) => await _app.MediaService.NextAsync();
    private void OnMuteClick(object s, RoutedEventArgs e) { _app.AudioMixer.ToggleMute(); SyncVolumeFromSystem(); }
    private void OnVolumeChanged(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingVolumeUi || _app == null || VolumePctText == null) return;
        int pct = (int)Math.Round(e.NewValue);
        VolumePctText.Text = $"{pct}%";
        _app.AudioMixer.SetMasterVolume(pct / 100f);
    }

    // ---- Screen & System Tools ----
    private void LaunchColorPicker()
    {
        var win = new ColorPickerWindow((hex, col) =>
        {
            _app.SystemServices.RecordClipboardText(hex);
            RenderClipboardList();
            ShowBanner($"Color Picked {hex}", "Copied to clipboard", col);
        });
        win.Show();
    }
    private void LaunchDrawOverlay()
    {
        var win = new DrawOverlayWindow(_app.ThemeManager.Current.Accent);
        win.Show();
    }
    private void LaunchOcrCapture()
    {
        var win = new OcrCaptureWindow(txt =>
        {
            _app.SystemServices.RecordClipboardText(txt);
            RenderClipboardList();
            ShowBanner("OCR Text Extracted", txt.Replace('\n', ' '), _app.ThemeManager.Current.Accent);
        });
        win.Show();
    }
    private void OnColorPickerClick(object s, RoutedEventArgs e) => LaunchColorPicker();
    private void OnDrawClick(object s, RoutedEventArgs e) => LaunchDrawOverlay();
    private void OnOcrClick(object s, RoutedEventArgs e) => LaunchOcrCapture();
    private void OnLauncherClick(object s, RoutedEventArgs e) => _app.ToggleLauncher();
    private void OnCoffeeClick(object s, RoutedEventArgs e)
    {
        bool next = !_app.SystemServices.CoffeeEnabled;
        _app.SystemServices.SetCoffeeMode(next);
        CoffeeBtn.Content = next ? "☕ Awake" : "☕ Coffee";
        ShowBanner(next ? "Coffee Stay-Awake ON" : "Coffee Stay-Awake OFF", next ? "PC & screen will stay awake" : "Normal sleep restored", Color.FromRgb(251, 191, 36));
    }
    private void OnVoiceMemoClick(object s, RoutedEventArgs e)
    {
        string msg = _app.VoiceMemo.ToggleRecording();
        VoiceMemoBtn.Content = _app.VoiceMemo.IsRecording ? "⏹ Stop" : "🎙 Memo";
        ShowBanner(_app.VoiceMemo.IsRecording ? "Recording Voice Memo" : "Voice Memo Saved", msg, _app.VoiceMemo.IsRecording ? Color.FromRgb(239, 68, 68) : Color.FromRgb(52, 211, 153));
    }

    // ---- Focus Timer ----
    private void OnTimerStartClick(object s, RoutedEventArgs e) { _timerRunning = !_timerRunning; TimerStartBtn.Content = _timerRunning ? "Pause" : "Start"; }
    private void OnTimerResetClick(object s, RoutedEventArgs e) { _timerRunning = false; _timerSec = 25 * 60; TimerText.Text = "25:00"; TimerStartBtn.Content = "Start"; }
    private void OnTimerMinusClick(object s, RoutedEventArgs e) { _timerSec = Math.Max(300, _timerSec - 300); TimerText.Text = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}"; }
    private void OnTimerPlusClick(object s, RoutedEventArgs e) { _timerSec = Math.Min(3600, _timerSec + 300); TimerText.Text = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}"; }

    // ---- Clipboard, Notes & File Shelf ----
    private void RenderClipboardList()
    {
        ClipboardList.Children.Clear();
        if (_app.SystemServices.ClipboardHistory.Count == 0)
        {
            ClipboardList.Children.Add(new TextBlock { Text = "Copy text to save here", Foreground = (Brush)FindResource("IslandMutedBrush"), FontSize = 10.5, Margin = new Thickness(0, 8, 0, 0) });
            return;
        }
        foreach (string item in _app.SystemServices.ClipboardHistory.Take(3))
        {
            string shortTxt = item.Length > 22 ? item[..21] + "…" : item;
            var btn = new Button { Content = shortTxt, Style = (Style)FindResource("GlassBtn"), Margin = new Thickness(0, 0, 0, 4), Padding = new Thickness(6, 3, 6, 3), FontSize = 10 };
            string full = item;
            btn.Click += (_, _) => { Clipboard.SetText(full); ShowBanner("Copied from History", shortTxt, _app.ThemeManager.Current.Accent); };
            ClipboardList.Children.Add(btn);
        }
    }

    private static string NotesPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "notes.md");
    private void LoadNotes() { try { if (File.Exists(NotesPath)) NotesBox.Text = File.ReadAllText(NotesPath); } catch { } }
    private void OnNotesChanged(object s, TextChangedEventArgs e) { try { Directory.CreateDirectory(Path.GetDirectoryName(NotesPath)!); File.WriteAllText(NotesPath, NotesBox.Text); } catch { } }

    private void OnFilesDropped(object s, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            foreach (string f in files) if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f);
            ShelfCountBtn.Content = $"{_shelfFiles.Count} files";
            ShowBanner("Added to File Shelf", $"{files.Length} file(s) parked (click count to open)", _app.ThemeManager.Current.Accent);
        }
    }
    private void OnClearShelfClick(object s, RoutedEventArgs e)
    {
        if (_shelfFiles.Count > 0)
        {
            Process.Start(new ProcessStartInfo(_shelfFiles[0]) { UseShellExecute = true });
            _shelfFiles.RemoveAt(0);
            ShelfCountBtn.Content = $"{_shelfFiles.Count} files";
        }
    }

    // ---- Taskbar & Style Studio ----
    private void OnToggleCustomTaskbarClick(object s, RoutedEventArgs e)
    {
        _app.Config.EnableCustomTaskbar = !_app.Config.EnableCustomTaskbar;
        _app.Config.Save();
        _app.ApplyModuleVisibility();
        ToggleCustomTbBtn.Content = _app.Config.EnableCustomTaskbar ? "Disable Custom Taskbar" : "Enable Custom Taskbar";
    }
    private void OnToggleNativeTaskbarClick(object s, RoutedEventArgs e)
    {
        if (_app.TaskbarWindow == null) return;
        _app.TaskbarWindow.Config.HideNativeTaskbar = !_app.TaskbarWindow.Config.HideNativeTaskbar;
        _app.TaskbarWindow.ApplyConfig();
        HideNativeTbBtn.Content = _app.TaskbarWindow.Config.HideNativeTaskbar ? "Hide Native Windows Taskbar: ON" : "Hide Native Windows Taskbar: OFF";
    }
    private void OnTbStyleIslands(object s, RoutedEventArgs e) { if (_app.TaskbarWindow != null) { _app.TaskbarWindow.Config.Style = TaskbarStyle.Islands; _app.TaskbarWindow.ApplyConfig(); } }
    private void OnTbStyleDock(object s, RoutedEventArgs e) { if (_app.TaskbarWindow != null) { _app.TaskbarWindow.Config.Style = TaskbarStyle.Dock; _app.TaskbarWindow.ApplyConfig(); } }
    private void OnTbStyleFull(object s, RoutedEventArgs e) { if (_app.TaskbarWindow != null) { _app.TaskbarWindow.Config.Style = TaskbarStyle.Full; _app.TaskbarWindow.ApplyConfig(); } }
    private void OnTbEdgeBottom(object s, RoutedEventArgs e) { if (_app.TaskbarWindow != null) { _app.TaskbarWindow.Config.Edge = TaskbarEdge.Bottom; _app.TaskbarWindow.ApplyConfig(); } }
    private void OnTbEdgeTop(object s, RoutedEventArgs e) { if (_app.TaskbarWindow != null) { _app.TaskbarWindow.Config.Edge = TaskbarEdge.Top; _app.TaskbarWindow.ApplyConfig(); } }
    private void OnTbSliderChanged(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_app?.TaskbarWindow == null || TbHeightSlider == null || TbRadiusSlider == null || TbOpacitySlider == null) return;
        _app.TaskbarWindow.Config.BarHeight = TbHeightSlider.Value;
        _app.TaskbarWindow.Config.CornerRadius = TbRadiusSlider.Value;
        _app.TaskbarWindow.Config.OpacityPercent = TbOpacitySlider.Value;
        _app.TaskbarWindow.ApplyConfig();
    }
    private void OnToggleWidgetsClick(object s, RoutedEventArgs e) => _app.ShowControlCenter();

    private void OnShapeMacOs(object s, RoutedEventArgs e) { _app.Config.CompactNotchShape = "macos"; _app.Config.Save(); }
    private void OnShapeSlim(object s, RoutedEventArgs e) { _app.Config.CompactNotchShape = "slim"; _app.Config.Save(); }
    private void OnShapeTrapezoid(object s, RoutedEventArgs e) { _app.Config.CompactNotchShape = "trapezoid"; _app.Config.Save(); }
    private void OnShapeMini(object s, RoutedEventArgs e) { _app.Config.CompactNotchShape = "mini"; _app.Config.Save(); }
    private void OnWallpaperAccentClick(object s, RoutedEventArgs e) => _app.ThemeManager.ApplyWallpaperAccent();
    private void OnPresetThemeClick(object s, RoutedEventArgs e) { if (s is Button b && b.Tag is string key) _app.ThemeManager.ApplyPreset(key); }

    // ---- Calculator ----
    private void BuildCalculatorButtons()
    {
        string[] keys = { "7","8","9","÷","4","5","6","×","1","2","3","-","C","0","=","+" };
        foreach (string k in keys)
        {
            var btn = new Button { Content = k, Style = (Style)FindResource(k == "=" ? "AccentBtn" : "GlassBtn"), Margin = new Thickness(3) };
            btn.Click += (_, _) => PressCalcKey(k);
            CalcGrid.Children.Add(btn);
        }
    }
    private void PressCalcKey(string k)
    {
        if (k == "C") { _calcDisplay = "0"; _calcAccum = 0; _calcOp = null; _calcReset = true; }
        else if (k is "+" or "-" or "×" or "÷") { _calcAccum = double.TryParse(_calcDisplay, out double v) ? v : 0; _calcOp = k; _calcReset = true; }
        else if (k == "=")
        {
            double cur = double.TryParse(_calcDisplay, out double v) ? v : 0;
            double res = _calcOp switch { "+" => _calcAccum + cur, "-" => _calcAccum - cur, "×" => _calcAccum * cur, "÷" => cur != 0 ? _calcAccum / cur : 0, _ => cur };
            _calcDisplay = res.ToString("G8"); _calcOp = null; _calcReset = true;
        }
        else { _calcDisplay = (_calcReset || _calcDisplay == "0") ? k : _calcDisplay + k; _calcReset = false; }
        CalcDisplay.Text = _calcDisplay;
    }
    private void OnCalcCopyClick(object s, RoutedEventArgs e) => Clipboard.SetText(_calcDisplay);
}

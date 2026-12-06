using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public partial class NotchWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _stateTimer;
    private readonly DispatcherTimer _focusTimer;
    private GlobalHotkeyManager? _hotkeys;

    private bool _hovered;
    private bool _pinned;
    private bool _customTaskbarOn;
    private int _themeIdx;
    private readonly string[] _themeKeys = { "obsidian", "graphite", "nord", "evergreen", "porcelain" };

    private int _timerSec = 25 * 60;
    private bool _timerRunning;
    private readonly List<string> _shelfFiles = new();

    private string _calcDisplay = "0";
    private double _calcAccum;
    private string? _calcOp;
    private bool _calcReset = true;

    private NotchDisplayState _currentState = NotchDisplayState.IdlePill;

    public NotchWindow(App app)
    {
        InitializeComponent();
        _app = app;
        BuildCalculatorButtons();
        LoadNotes();
        Loaded += OnLoaded;

        _app.MediaService.MediaChanged += snap => Dispatcher.Invoke(() => UpdateMediaUi(snap));

        _stateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) };
        _stateTimer.Tick += (_, _) => EvaluateState();
        _stateTimer.Start();

        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += (_, _) =>
        {
            if (!_timerRunning) return;
            if (_timerSec > 0) _timerSec--;
            else _timerRunning = false;
            TimerText.Text = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}";
            TimerStartBtn.Content = _timerRunning ? "Pause" : "Start";
        };
        _focusTimer.Start();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        _hotkeys = new GlobalHotkeyManager(hwnd);
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x4E, () =>
        {
            _pinned = !_pinned;
            PinBtn.Content = _pinned ? "Pinned" : "Pin";
            EvaluateState();
        });
        _hotkeys.Register(GlobalHotkeyManager.MOD_ALT, 0x20, () => _app.ToggleLauncher());
        CenterTop(10);
        UpdateMediaUi(_app.MediaService.Current);
    }

    private void OnShellMouseEnter(object sender, MouseEventArgs e) { _hovered = true; EvaluateState(); }
    private void OnShellMouseLeave(object sender, MouseEventArgs e) { _hovered = false; EvaluateState(); }

    private void EvaluateState()
    {
        string now = DateTime.Now.ToString("HH:mm");
        CompactClockText.Text = _timerRunning ? $"{_timerSec / 60:D2}:{_timerSec % 60:D2}" : now;
        IdleClockText.Text = now;
        HubClockText.Text = now;

        bool mic = SystemServices.IsPrivacyDeviceInUse("microphone");
        bool cam = SystemServices.IsPrivacyDeviceInUse("webcam");
        var micVis = mic ? Visibility.Visible : Visibility.Collapsed;
        var camVis = cam ? Visibility.Visible : Visibility.Collapsed;
        CompactMicDot.Visibility = IdleMicDot.Visibility = HubMicDot.Visibility = micVis;
        CompactCamDot.Visibility = IdleCamDot.Visibility = HubCamDot.Visibility = camVis;

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var next = _app.WindowMonitor.Evaluate(
            hwnd, _hovered, _pinned,
            shrinkOnMaximized: true, expandOnDesktop: true, hideOnFullscreen: true);

        HubStatusText.Text = _app.WindowMonitor.IsOnDesktop ? " • Desktop" : (_pinned ? " • Pinned" : " • Active");

        if (next == _currentState) return;
        _currentState = next;

        if (next == NotchDisplayState.HiddenFullscreen) { Hide(); return; }
        if (!IsVisible) Show();

        CompactView.Visibility = next == NotchDisplayState.CompactNotch ? Visibility.Visible : Visibility.Collapsed;
        IdleView.Visibility = next == NotchDisplayState.IdlePill ? Visibility.Visible : Visibility.Collapsed;
        HubView.Visibility = next == NotchDisplayState.ExpandedHub ? Visibility.Visible : Visibility.Collapsed;

        switch (next)
        {
            case NotchDisplayState.CompactNotch:
                AnimateShell(136, 22, 0, new CornerRadius(0, 0, 12, 12));
                break;
            case NotchDisplayState.ExpandedHub:
                AnimateShell(590, 276, 10, new CornerRadius(22));
                break;
            default:
                AnimateShell(236, 34, 10, new CornerRadius(17));
                break;
        }
    }

    private void UpdateMediaUi(MediaSnapshot snap)
    {
        if (snap.HasSession)
        {
            IdleTrackText.Text = snap.Title;
            MediaTitleText.Text = snap.Title;
            MediaArtistText.Text = string.IsNullOrWhiteSpace(snap.Artist) ? "Now Playing" : snap.Artist;
            PlayPauseBtn.Content = snap.IsPlaying ? "⏸" : "▶";
        }
        else
        {
            IdleTrackText.Text = "AetherNotch";
            MediaTitleText.Text = "No media playing";
            MediaArtistText.Text = "Play Spotify, YouTube, or any app";
            PlayPauseBtn.Content = "▶";
        }
    }

    private void AnimateShell(double targetW, double targetH, double targetTop, CornerRadius radius)
    {
        RootShell.CornerRadius = radius;
        double targetLeft = (SystemParameters.PrimaryScreenWidth - targetW) / 2.0;
        var dur = TimeSpan.FromMilliseconds(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        BeginAnimation(WidthProperty, new DoubleAnimation(targetW, dur) { EasingFunction = ease });
        BeginAnimation(HeightProperty, new DoubleAnimation(targetH, dur) { EasingFunction = ease });
        BeginAnimation(LeftProperty, new DoubleAnimation(targetLeft, dur) { EasingFunction = ease });
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
    }

    private void CenterTop(double top)
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = top;
    }

    // ---- Top Bar & Tabs ----
    private void SetActiveTab(int idx)
    {
        BentoGridPane.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
        CalcPane.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
        TaskbarPane.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;
        TabBentoBtn.Style = (Style)FindResource(idx == 0 ? "AccentBtn" : "GlassBtn");
        TabCalcBtn.Style = (Style)FindResource(idx == 1 ? "AccentBtn" : "GlassBtn");
        TabTaskbarBtn.Style = (Style)FindResource(idx == 2 ? "AccentBtn" : "GlassBtn");
    }

    private void OnTabBentoClick(object sender, RoutedEventArgs e) => SetActiveTab(0);
    private void OnTabCalcClick(object sender, RoutedEventArgs e) => SetActiveTab(1);
    private void OnTabTaskbarClick(object sender, RoutedEventArgs e) => SetActiveTab(2);
    private void OnPinClick(object sender, RoutedEventArgs e) { _pinned = !_pinned; PinBtn.Content = _pinned ? "Pinned" : "Pin"; EvaluateState(); }
    private void OnExitClick(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    // ---- Media & Volume ----
    private async void OnPrevClick(object sender, RoutedEventArgs e) => await _app.MediaService.PreviousAsync();
    private async void OnPlayPauseClick(object sender, RoutedEventArgs e) => await _app.MediaService.TogglePlayPauseAsync();
    private async void OnNextClick(object sender, RoutedEventArgs e) => await _app.MediaService.NextAsync();
    private void OnVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VolumePctText == null) return;
        int pct = (int)Math.Round(e.NewValue);
        VolumePctText.Text = $"{pct}%";
        _app.AudioMixer.SetMasterVolume(pct / 100f);
    }

    // ---- Quick Tools ----
    private void OnCoffeeClick(object sender, RoutedEventArgs e)
    {
        bool next = !_app.SystemServices.CoffeeEnabled;
        _app.SystemServices.SetCoffeeMode(next);
        CoffeeBtn.Content = next ? "☕ Awake ON" : "☕ Coffee";
    }
    private void OnSnipClick(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("ms-screenclip:") { UseShellExecute = true });
    private void OnLauncherClick(object sender, RoutedEventArgs e) => _app.ToggleLauncher();
    private void OnCycleThemeClick(object sender, RoutedEventArgs e)
    {
        _themeIdx = (_themeIdx + 1) % _themeKeys.Length;
        _app.ThemeManager.ApplyPreset(_themeKeys[_themeIdx]);
    }
    private void OnWallpaperAccentClick(object sender, RoutedEventArgs e) => _app.ThemeManager.ApplyWallpaperAccent();
    private void OnToggleCustomTaskbarClick(object sender, RoutedEventArgs e)
    {
        _customTaskbarOn = !_customTaskbarOn;
        _app.ToggleCustomTaskbar(_customTaskbarOn);
        ToggleCustomTbBtn.Content = _customTaskbarOn ? "Disable Custom Taskbar" : "Enable Custom Taskbar";
    }

    // ---- Focus Timer ----
    private void OnTimerStartClick(object sender, RoutedEventArgs e) { _timerRunning = !_timerRunning; TimerStartBtn.Content = _timerRunning ? "Pause" : "Start"; }
    private void OnTimerResetClick(object sender, RoutedEventArgs e) { _timerRunning = false; _timerSec = 25 * 60; TimerText.Text = "25:00"; TimerStartBtn.Content = "Start"; }
    private void OnTimerPlusClick(object sender, RoutedEventArgs e) { _timerSec = Math.Min(3600, _timerSec + 300); TimerText.Text = $"{_timerSec / 60:D2}:{_timerSec % 60:D2}"; }

    // ---- Notes & File Shelf ----
    private static string NotesPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "notes.md");
    private void LoadNotes()
    {
        try { if (File.Exists(NotesPath)) NotesBox.Text = File.ReadAllText(NotesPath); } catch { }
    }
    private void OnNotesChanged(object sender, TextChangedEventArgs e)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(NotesPath)!); File.WriteAllText(NotesPath, NotesBox.Text); } catch { }
    }
    private void OnFilesDropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            foreach (string f in files)
                if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f);
            if (_shelfFiles.Count > 4) _shelfFiles.RemoveRange(4, _shelfFiles.Count - 4);
            RenderShelf();
            _pinned = true; PinBtn.Content = "Pinned"; EvaluateState();
        }
    }
    private void OnClearShelfClick(object sender, RoutedEventArgs e) { _shelfFiles.Clear(); RenderShelf(); }
    private void RenderShelf()
    {
        ShelfList.Children.Clear();
        if (_shelfFiles.Count == 0)
        {
            ShelfList.Children.Add(new TextBlock { Text = "Drop files onto the island", Foreground = (Brush)FindResource("IslandMutedBrush"), FontSize = 10.5, Margin = new Thickness(0, 8, 0, 0) });
            return;
        }
        foreach (string path in _shelfFiles)
        {
            var btn = new Button
            {
                Content = Path.GetFileName(path),
                Style = (Style)FindResource("GlassBtn"),
                Margin = new Thickness(0, 0, 0, 4),
                Padding = new Thickness(6, 3, 6, 3)
            };
            btn.Click += (_, _) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            ShelfList.Children.Add(btn);
        }
    }

    // ---- Calculator ----
    private void BuildCalculatorButtons()
    {
        string[] keys = { "7","8","9","÷","4","5","6","×","1","2","3","-","C","0","=","+" };
        foreach (string k in keys)
        {
            var btn = new Button
            {
                Content = k,
                Style = (Style)FindResource(k == "=" ? "AccentBtn" : "GlassBtn"),
                Margin = new Thickness(3)
            };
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
    private void OnCalcCopyClick(object sender, RoutedEventArgs e) => Clipboard.SetText(_calcDisplay);
}

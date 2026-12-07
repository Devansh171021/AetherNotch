using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using AetherNotch.App.Core;
using AetherNotch.App.Tools;
using WinForms = System.Windows.Forms;

namespace AetherNotch.App.UI;

public partial class NotchWindow : Window
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private const int WM_DEVICECHANGE = 0x0219;
    private const int DBT_DEVICEARRIVAL = 0x8000;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }
    [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern short GetKeyState(int nVirtKey);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);

    private readonly App _app;
    private readonly DispatcherTimer _pollTimer;
    private readonly DispatcherTimer _slowTimer;
    private readonly DispatcherTimer _focusTimer;
    private readonly DispatcherTimer _bannerTimer;
    private GlobalHotkeyManager? _hotkeys;
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(6) };

    private bool _ready;
    private bool _pinned;
    private bool _expanded;
    private bool _cursorInside;
    private long _hoverEnterTick;
    private long _hoverLeaveTick;

    private bool _bannerActive;
    private string _bannerTitle = "";
    private string _bannerSub = "";
    private string _bannerColor = "#f27a2e";

    private bool _lastCaps;
    private bool _lastNum;
    private string _lastMode = "";

    private int _timerSec = 25 * 60;
    private int _timerTotal = 25 * 60;
    private bool _timerRunning;
    private bool _stopwatchMode;
    private int _stopwatchSec;
    private readonly List<string> _shelfFiles = new();

    private string _weatherCity = "Local";
    private int _weatherTempC = 28;
    private string _weatherDesc = "Clear";
    private int _weatherHighC = 31;
    private int _weatherLowC = 23;
    private int _weatherHumidity = 62;
    private int _weatherWindKmh = 11;

    private string _cachedAlbumB64 = "";
    private string _cachedAlbumKey = "";
    private SystemStatsSnapshot _lastStats = new(0, 0, 0, 0);

    public NotchWindow(App app)
    {
        _app = app;
        InitializeComponent();
        Loaded += OnLoaded;
        Closed += OnClosed;

        _app.MediaService.MediaChanged += _ => Dispatcher.Invoke(PushLiveState);
        _app.PluginHost.PluginTileUpdated += (_, _) => Dispatcher.Invoke(PushLiveState);

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _pollTimer.Tick += (_, _) => PollCursorAndState();
        _pollTimer.Start();

        _slowTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _slowTimer.Tick += (_, _) =>
        {
            _lastStats = _app.Telemetry.Sample();
            CheckLockKeys();
            PushLiveState();
        };
        _slowTimer.Start();

        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += (_, _) =>
        {
            if (_stopwatchMode && _timerRunning) _stopwatchSec++;
            else if (_timerRunning)
            {
                if (_timerSec > 0) _timerSec--;
                else { _timerRunning = false; ShowBanner("Focus Complete", "Take a short break", "#34d399"); }
            }
        };
        _focusTimer.Start();

        _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2400) };
        _bannerTimer.Tick += (_, _) => { _bannerTimer.Stop(); _bannerActive = false; PushLiveState(); };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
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

        PositionWindow(340, 68);
        await InitWebViewAsync();
        _ = FetchWeatherAsync();
    }

    private async Task InitWebViewAsync()
    {
        try
        {
            string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Web.EnsureCoreWebView2Async(env);
            Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            Web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            Web.CoreWebView2.WebMessageReceived += OnWebMessage;
            Web.NavigateToString(NotchHtml.Content);
        }
        catch (Exception ex) { App.LogError("NotchWebView", ex); }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _pollTimer.Stop();
        _slowTimer.Stop();
        _focusTimer.Stop();
        _hotkeys?.Dispose();
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) RemoveClipboardFormatListener(hwnd);
    }

    public void ApplyLiveConfig()
    {
        _lastMode = "";
        PushLiveState();
    }

    private void TogglePinned()
    {
        _pinned = !_pinned;
        _expanded = _pinned;
        PushLiveState();
    }

    private void PollCursorAndState()
    {
        if (!_app.Config.EnableDynamicIsland || !_ready) return;

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var mon = _app.WindowMonitor.Evaluate(
            hwnd,
            isHovered: false,
            isPinned: false,
            shrinkOnMaximized: _app.Config.VisibilityMode == "smart",
            expandOnDesktop: false,
            hideOnFullscreen: _app.Config.HideOnFullscreen);

        if (mon == NotchDisplayState.HiddenFullscreen || _app.Config.VisibilityMode == "hidden")
        {
            if (IsVisible && !_pinned) Hide();
            return;
        }
        if (!IsVisible) Show();

        if (!GetCursorPos(out POINT pt)) return;
        var src = PresentationSource.FromVisual(this);
        double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        double cx = pt.X / dpiX;
        double cy = pt.Y / dpiY;

        bool inside = cx >= Left - 6 && cx <= Left + Width + 6 && cy >= Top && cy <= Top + Height + 6;
        long now = Environment.TickCount64;

        if (inside && !_cursorInside)
        {
            _cursorInside = true;
            _hoverEnterTick = now;
        }
        else if (!inside && _cursorInside)
        {
            _cursorInside = false;
            _hoverLeaveTick = now;
        }

        if (_app.Config.OpensOn == "hover")
        {
            if (_cursorInside && !_expanded && now - _hoverEnterTick >= Math.Clamp(_app.Config.HoverOpenDelayMs, 0, 800))
                _expanded = true;
            else if (!_cursorInside && _expanded && !_pinned && now - _hoverLeaveTick >= Math.Clamp(_app.Config.CloseDelayMs, 40, 1200))
                _expanded = false;
        }

        string mode = _expanded || _pinned
            ? "expanded"
            : _bannerActive
                ? "banner"
                : _app.Config.VisibilityMode == "minimal"
                    ? "arrow"
                    : (mon == NotchDisplayState.CompactNotch ? (_app.Config.MaximizedBehavior == "arrow" ? "arrow" : "compact") : "resting");

        if (mode != _lastMode)
        {
            _lastMode = mode;
            double scale = Math.Clamp(_app.Config.NotchSizePercent / 100.0, 0.75, 1.3);
            switch (mode)
            {
                case "expanded": PositionWindow(700, 386); break;
                case "banner":   PositionWindow(380, 74); break;
                case "arrow":    PositionWindow(130, 32); break;
                case "compact":  PositionWindow(Math.Round(210 * scale), 42); break;
                default:         PositionWindow(Math.Round(340 * scale), 64); break;
            }
            PushLiveState();
        }

        // Send normalized eye-tracking coordinates when Eyes are enabled and notch is closed
        if (_app.Config.EnableEyes && mode != "expanded" && Web.CoreWebView2 != null)
        {
            double nx = Math.Clamp((cx - (Left + Width / 2.0)) / 420.0, -1, 1);
            double ny = Math.Clamp((cy - (Top + Height / 2.0)) / 320.0, -1, 1);
            _ = Web.CoreWebView2.ExecuteScriptAsync($"window.setEyePos && window.setEyePos({nx:F2},{ny:F2},{(_cursorInside ? "true" : "false")});");
        }
    }

    private void PositionWindow(double w, double h)
    {
        Width = w;
        Height = h;
        Left = Math.Round((SystemParameters.PrimaryScreenWidth - w) / 2.0);
        Top = 0;
    }

    private void CheckLockKeys()
    {
        bool caps = (GetKeyState(0x14) & 1) != 0;
        bool num = (GetKeyState(0x90) & 1) != 0;
        if (caps != _lastCaps) { _lastCaps = caps; ShowBanner(caps ? "Caps Lock ON" : "Caps Lock OFF", "Keyboard lock", caps ? "#34d399" : "#94a3b8"); }
        else if (num != _lastNum) { _lastNum = num; ShowBanner(num ? "Num Lock ON" : "Num Lock OFF", "Keyboard lock", num ? "#34d399" : "#94a3b8"); }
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
                    ShowBanner("Copied to Clipboard", txt.Replace('\n', ' ').Trim(), _app.ThemeManager.AccentHex);
                }
            }
            catch { }
        }
        else if (msg == WM_DEVICECHANGE)
        {
            int wp = wParam.ToInt32();
            if (wp == DBT_DEVICEARRIVAL) ShowBanner("USB Connected", "Hardware device attached", "#34d399");
            else if (wp == DBT_DEVICEREMOVECOMPLETE) ShowBanner("USB Removed", "Hardware device disconnected", "#f59e0b");
        }
        return IntPtr.Zero;
    }

    private void ShowBanner(string title, string sub, string color)
    {
        if (!_app.Config.ShowEventsOverApps) return;
        _bannerTitle = title;
        _bannerSub = sub.Length > 48 ? sub[..47] + "…" : sub;
        _bannerColor = color;
        _bannerActive = true;
        _bannerTimer.Stop();
        _bannerTimer.Start();
        PushLiveState();
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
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
                    PushLiveState();
                    break;
                case "openClick":
                    _expanded = true;
                    PushLiveState();
                    break;
                case "closeClick":
                    _pinned = false;
                    _expanded = false;
                    PushLiveState();
                    break;
                case "togglePin":
                    TogglePinned();
                    break;
                case "openSettings":
                    _app.ShowControlCenter();
                    break;
                case "mediaPrev": await _app.MediaService.PreviousAsync(); break;
                case "mediaPlayPause": await _app.MediaService.TogglePlayPauseAsync(); break;
                case "mediaNext": await _app.MediaService.NextAsync(); break;
                case "setMasterVol":
                    _app.AudioMixer.SetMasterVolume((float)(root.GetProperty("val").GetDouble() / 100.0));
                    PushLiveState();
                    break;
                case "toggleMute":
                    _app.AudioMixer.ToggleMute();
                    PushLiveState();
                    break;
                case "setAppVol":
                    _app.AudioMixer.SetAppVolume(root.GetProperty("pid").GetInt32(), (float)(root.GetProperty("val").GetDouble() / 100.0));
                    break;
                case "setOutput":
                    _app.AudioMixer.SetDefaultOutputDevice(root.GetProperty("id").GetString() ?? "");
                    PushLiveState();
                    break;
                case "timerToggle":
                    _timerRunning = !_timerRunning;
                    PushLiveState();
                    break;
                case "timerReset":
                    _timerRunning = false;
                    _timerSec = _timerTotal;
                    _stopwatchSec = 0;
                    PushLiveState();
                    break;
                case "timerPreset":
                    _stopwatchMode = root.GetProperty("mode").GetString() == "stopwatch";
                    int mins = root.GetProperty("mins").GetInt32();
                    _timerRunning = false;
                    _timerTotal = mins * 60;
                    _timerSec = _timerTotal;
                    _stopwatchSec = 0;
                    PushLiveState();
                    break;
                case "copyText":
                    Clipboard.SetText(root.GetProperty("text").GetString() ?? "");
                    ShowBanner("Copied", "Saved to clipboard", _app.ThemeManager.AccentHex);
                    break;
                case "saveNotes":
                    SaveNotes(root.GetProperty("text").GetString() ?? "");
                    break;
                case "browseFiles":
                    var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Add files to AetherNotch Shelf" };
                    if (dlg.ShowDialog() == true)
                    {
                        foreach (string f in dlg.FileNames) if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f);
                        PushLiveState();
                    }
                    break;
                case "openFile":
                    string fp = root.GetProperty("path").GetString() ?? "";
                    if (File.Exists(fp)) Process.Start(new ProcessStartInfo(fp) { UseShellExecute = true });
                    break;
                case "clearFiles":
                    _shelfFiles.Clear();
                    PushLiveState();
                    break;
                case "tool":
                    RunQuickTool(root.GetProperty("name").GetString() ?? "");
                    break;
                case "pluginEvent":
                    _app.PluginHost.SendMessage(
                        root.GetProperty("pluginId").GetString() ?? "",
                        new { type = "event", id = root.GetProperty("id").GetString(), kind = root.GetProperty("kind").GetString(), value = root.GetProperty("val").ToString() });
                    break;
            }
        }
        catch (Exception ex) { App.LogError("NotchWebMsg", ex); }
    }

    private void RunQuickTool(string name)
    {
        switch (name)
        {
            case "color": LaunchColorPicker(); break;
            case "draw": LaunchDrawOverlay(); break;
            case "ocr": LaunchOcrCapture(); break;
            case "coffee":
                bool next = !_app.SystemServices.CoffeeEnabled;
                _app.SystemServices.SetCoffeeMode(next);
                ShowBanner(next ? "Coffee Stay-Awake ON" : "Coffee OFF", next ? "PC stays awake" : "Normal sleep", "#f59e0b");
                break;
            case "memo":
                string msg = _app.VoiceMemo.ToggleRecording();
                ShowBanner(_app.VoiceMemo.IsRecording ? "Recording Memo" : "Memo Saved", msg, _app.VoiceMemo.IsRecording ? "#ef4444" : "#34d399");
                break;
            case "launcher":
                _app.ToggleLauncher();
                break;
        }
        PushLiveState();
    }

    private void LaunchColorPicker()
    {
        var win = new ColorPickerWindow((hex, _) =>
        {
            _app.SystemServices.RecordClipboardText(hex);
            ShowBanner($"Color {hex}", "Copied to clipboard", hex);
        });
        win.Show();
    }
    private void LaunchDrawOverlay() => new DrawOverlayWindow(_app.ThemeManager.Current.Accent).Show();
    private void LaunchOcrCapture()
    {
        var win = new OcrCaptureWindow(txt =>
        {
            _app.SystemServices.RecordClipboardText(txt);
            ShowBanner("OCR Extracted", txt.Replace('\n', ' '), _app.ThemeManager.AccentHex);
        });
        win.Show();
    }

    private void OnFilesDropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            foreach (string f in files) if (!_shelfFiles.Contains(f)) _shelfFiles.Insert(0, f);
            ShowBanner("Parked on File Shelf", $"{files.Length} file(s) added", _app.ThemeManager.AccentHex);
            PushLiveState();
        }
    }

    private static string NotesPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "notes.md");
    private static string LoadNotes() { try { return File.Exists(NotesPath) ? File.ReadAllText(NotesPath) : ""; } catch { return ""; } }
    private static void SaveNotes(string txt) { try { Directory.CreateDirectory(Path.GetDirectoryName(NotesPath)!); File.WriteAllText(NotesPath, txt); } catch { } }

    private async Task FetchWeatherAsync()
    {
        try
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("AetherNotch/4.0");
            string json = await _http.GetStringAsync("https://wttr.in/?format=j1");
            using var doc = JsonDocument.Parse(json);
            var cur = doc.RootElement.GetProperty("current_condition")[0];
            _weatherTempC = int.TryParse(cur.GetProperty("temp_C").GetString(), out int tc) ? tc : 28;
            _weatherHumidity = int.TryParse(cur.GetProperty("humidity").GetString(), out int hm) ? hm : 60;
            _weatherWindKmh = int.TryParse(cur.GetProperty("windspeedKmph").GetString(), out int ws) ? ws : 10;
            _weatherDesc = cur.GetProperty("weatherDesc")[0].GetProperty("value").GetString() ?? "Clear";
            var area = doc.RootElement.GetProperty("nearest_area")[0];
            _weatherCity = area.GetProperty("areaName")[0].GetProperty("value").GetString() ?? "Local";
            var w0 = doc.RootElement.GetProperty("weather")[0];
            _weatherHighC = int.TryParse(w0.GetProperty("maxtempC").GetString(), out int hi) ? hi : _weatherTempC + 3;
            _weatherLowC = int.TryParse(w0.GetProperty("mintempC").GetString(), out int lo) ? lo : _weatherTempC - 4;
            Dispatcher.Invoke(PushLiveState);
        }
        catch { }
    }

    private string GetAlbumArtBase64(MediaSnapshot snap)
    {
        string key = $"{snap.Title}|{snap.Artist}";
        if (key == _cachedAlbumKey) return _cachedAlbumB64;
        _cachedAlbumKey = key;
        if (snap.AlbumArt == null) { _cachedAlbumB64 = ""; return ""; }
        try
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(snap.AlbumArt));
            using var ms = new MemoryStream();
            enc.Save(ms);
            _cachedAlbumB64 = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }
        catch { _cachedAlbumB64 = ""; }
        return _cachedAlbumB64;
    }

    private void PushLiveState()
    {
        if (!_ready || Web.CoreWebView2 == null) return;
        try
        {
            var now = DateTime.Now;
            string timeFmt = _app.Config.TimeFormat == "24h" ? "HH:mm" : (_app.Config.TimeFormat == "12h" ? "h:mm tt" : "h:mm tt");
            var power = WinForms.SystemInformation.PowerStatus;
            int batPct = (int)Math.Round((double)Math.Clamp(power.BatteryLifePercent * 100f, 0f, 100f));
            bool charging = power.PowerLineStatus == WinForms.PowerLineStatus.Online;

            var snap = _app.MediaService.Current;
            int dispTemp = _app.Config.TempUnit == "f" ? (int)Math.Round(_weatherTempC * 9.0 / 5.0 + 32) : _weatherTempC;
            int dispHi = _app.Config.TempUnit == "f" ? (int)Math.Round(_weatherHighC * 9.0 / 5.0 + 32) : _weatherHighC;
            int dispLo = _app.Config.TempUnit == "f" ? (int)Math.Round(_weatherLowC * 9.0 / 5.0 + 32) : _weatherLowC;

            var payload = new
            {
                mode = string.IsNullOrEmpty(_lastMode) ? "resting" : _lastMode,
                pinned = _pinned,
                accent = _app.ThemeManager.AccentHex,
                config = _app.Config,
                time = now.ToString(timeFmt),
                shortDate = now.ToString("ddd, d MMM"),
                battery = batPct,
                charging,
                micActive = _app.Config.ShowClosedPrivacy && SystemServices.IsPrivacyDeviceInUse("microphone"),
                camActive = _app.Config.ShowClosedPrivacy && SystemServices.IsPrivacyDeviceInUse("webcam"),
                coffeeOn = _app.SystemServices.CoffeeEnabled,
                memoRec = _app.VoiceMemo.IsRecording,
                banner = new { active = _bannerActive, title = _bannerTitle, sub = _bannerSub, color = _bannerColor },
                stats = new { cpu = Math.Round((double)_lastStats.CpuPercent), ram = Math.Round((double)_lastStats.RamPercent), down = Math.Round((double)_lastStats.NetDownKBps, 1), up = Math.Round((double)_lastStats.NetUpKBps, 1) },
                media = new { has = snap.HasSession, playing = snap.IsPlaying, title = snap.Title, artist = snap.Artist, lyric = snap.LyricLine ?? "", art = GetAlbumArtBase64(snap) },
                spectrum = _app.WasapiLoopback.GetBandsCopy().Take(20).ToArray(),
                audio = new
                {
                    master = (int)Math.Round((double)_app.AudioMixer.MasterVolume * 100.0),
                    muted = _app.AudioMixer.IsMuted,
                    apps = _app.AudioMixer.GetActiveSessions().Take(6).Select(a => new { pid = a.ProcessId, name = a.DisplayName, vol = (int)Math.Round((double)a.Volume * 100.0), muted = a.IsMuted }),
                    outputs = _app.AudioMixer.GetOutputDevices().Select(d => new { id = d.Id, name = d.FriendlyName, isDefault = d.IsDefault })
                },
                timer = new { sec = _stopwatchMode ? _stopwatchSec : _timerSec, total = _timerTotal, running = _timerRunning, stopwatch = _stopwatchMode },
                clipboard = _app.SystemServices.ClipboardHistory.Take(14).ToList(),
                files = _shelfFiles.Select(f => new { path = f, name = Path.GetFileName(f) }),
                notes = LoadNotes(),
                weather = new { city = _weatherCity, temp = dispTemp, hi = dispHi, lo = dispLo, unit = _app.Config.TempUnit == "f" ? "°F" : "°C", desc = _weatherDesc, hum = _weatherHumidity, wind = _weatherWindKmh },
                plugins = _app.PluginHost.GetTilesSnapshot().Select(kv => new { id = kv.Key, title = kv.Key })
            };

            string json = JsonSerializer.Serialize(payload);
            _ = Web.CoreWebView2.ExecuteScriptAsync($"window.updateNotch && window.updateNotch({json});");
        }
        catch { }
    }
}

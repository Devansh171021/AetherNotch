using System.IO;
using System.Windows.Threading;
using AetherNotch.App.Core;

namespace AetherNotch.App.Widgets;

public sealed class WidgetManager : IDisposable
{
    private readonly App _app;
    private readonly Dictionary<string, WebWidgetWindow> _open = new();
    private readonly DispatcherTimer _fastTick;
    private readonly DispatcherTimer _slowTick;
    private SystemStatsSnapshot _lastStats = new(0, 0, 0, 0);

    public WidgetManager(App app)
    {
        _app = app;
        WidgetCatalog.EnsureExtractedToDisk();

        _slowTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _slowTick.Tick += (_, _) =>
        {
            _lastStats = _app.Telemetry.Sample();
            if (!_app.WasapiLoopback.HasActiveAudio) BroadcastTelemetry();
        };
        _slowTick.Start();

        _fastTick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _fastTick.Tick += (_, _) =>
        {
            if (_open.Count > 0 && _app.WasapiLoopback.HasActiveAudio)
                BroadcastTelemetry();
        };
        _fastTick.Start();
    }

    public bool IsWidgetActive(string id) => _open.ContainsKey(id);

    public void RestoreFromConfig()
    {
        foreach (var pl in _app.Config.ActiveWidgets.ToList())
            OpenWidget(pl.Id, pl, save: false);
        SetAllLocked(_app.Config.WidgetsLocked);
    }

    public bool ToggleWidget(string id)
    {
        if (_open.TryGetValue(id, out var existing))
        {
            existing.Close();
            _open.Remove(id);
            _app.Config.ActiveWidgets.RemoveAll(w => w.Id == id);
            _app.Config.Save();
            return false;
        }
        var def = WidgetCatalog.BuiltIn.FirstOrDefault(w => w.Id == id);
        if (def == null) return false;
        var pl = new WidgetPlacement
        {
            Id = def.Id,
            Left = 48 + (_open.Count % 3) * 300,
            Top = 84 + (_open.Count / 3) * 200,
            Width = def.DefaultW,
            Height = def.DefaultH
        };
        OpenWidget(def.Id, pl, save: true);
        return true;
    }

    public void SetAllLocked(bool locked)
    {
        _app.Config.WidgetsLocked = locked;
        _app.Config.Save();
        foreach (var w in _open.Values) w.SetLocked(locked);
    }

    private void OpenWidget(string id, WidgetPlacement pl, bool save)
    {
        if (_open.ContainsKey(id)) return;
        string htmlPath = Path.Combine(WidgetCatalog.WidgetsDir, id, "index.html");
        if (!File.Exists(htmlPath)) return;

        var win = new WebWidgetWindow(
            pl,
            htmlPath,
            onMoved: () => _app.Config.Save(),
            onCloseRequested: () => ToggleWidget(id));
        win.Show();
        win.SetLocked(_app.Config.WidgetsLocked);
        _open[id] = win;

        if (save && !_app.Config.ActiveWidgets.Any(w => w.Id == id))
        {
            _app.Config.ActiveWidgets.Add(pl);
            _app.Config.Save();
        }
    }

    private void BroadcastTelemetry()
    {
        if (_open.Count == 0) return;
        var now = DateTime.Now;
        int daysInYear = DateTime.IsLeapYear(now.Year) ? 366 : 365;
        double dayProg = (now.Hour * 3600 + now.Minute * 60 + now.Second) / 864.0;

        var media = _app.MediaService.Current;
        var payload = new
        {
            time = now.ToString("HH:mm"),
            weekday = now.ToString("dddd"),
            shortDate = now.ToString("MMM d"),
            fullDate = now.ToString("d MMMM yyyy"),
            isoDate = now.ToString("yyyy.MM.dd"),
            dayOfYear = now.DayOfYear,
            yearProgress = now.DayOfYear * 100.0 / daysInYear,
            dayProgress = dayProg,
            cpu = _lastStats.CpuPercent,
            ram = _lastStats.RamPercent,
            netDown = _lastStats.NetDownKBps,
            netUp = _lastStats.NetUpKBps,
            accent = _app.ThemeManager.AccentHex,
            spectrum = _app.WasapiLoopback.GetBandsCopy(),
            media = new
            {
                hasSession = media.HasSession,
                isPlaying = media.IsPlaying,
                title = media.Title,
                artist = media.Artist,
                lyric = media.LyricLine ?? ""
            }
        };

        foreach (var win in _open.Values) win.PushTelemetry(payload);
    }

    public void Dispose()
    {
        _fastTick.Stop();
        _slowTick.Stop();
        foreach (var w in _open.Values) w.Close();
        _open.Clear();
    }
}

using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Windows.Media.Control;

namespace AetherNotch.App.Core;

public record MediaSnapshot(bool HasSession, bool IsPlaying, string Title, string Artist, BitmapImage? AlbumArt, string? LyricLine);

public sealed class MediaService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(4) };
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private string _lastTrackKey = "";
    private string? _cachedLyric;

    public MediaSnapshot Current { get; private set; } = new(false, false, "", "", null, null);
    public event Action<MediaSnapshot>? MediaChanged;

    public async Task InitializeAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += async (_, _) => await RefreshAsync();
            await RefreshAsync();
        }
        catch { }
    }

    public async Task RefreshAsync()
    {
        var session = _manager?.GetCurrentSession();
        if (session == null)
        {
            Current = new(false, false, "", "", null, null);
            MediaChanged?.Invoke(Current);
            return;
        }
        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var pb = session.GetPlaybackInfo();
            bool playing = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            string title = props.Title ?? "";
            string artist = props.Artist ?? "";

            BitmapImage? art = null;
            if (props.Thumbnail != null)
            {
                try
                {
                    using var stream = await props.Thumbnail.OpenReadAsync();
                    using var netStream = stream.AsStreamForRead();
                    using var ms = new MemoryStream();
                    await netStream.CopyToAsync(ms);
                    ms.Position = 0;
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 96;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    art = bmp;
                }
                catch { }
            }

            string key = $"{artist}|{title}";
            if (key != _lastTrackKey && !string.IsNullOrWhiteSpace(title))
            {
                _lastTrackKey = key;
                _cachedLyric = null;
                _ = FetchLyricSnippetAsync(artist, title);
            }

            Current = new(!string.IsNullOrWhiteSpace(title), playing, title, artist, art, _cachedLyric);
            MediaChanged?.Invoke(Current);
        }
        catch { }
    }

    private async Task FetchLyricSnippetAsync(string artist, string title)
    {
        try
        {
            string url = $"https://lrclib.net/api/get?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}";
            string json = await Http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("plainLyrics", out var pl))
            {
                string? first = pl.GetString()?.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
                if (!string.IsNullOrWhiteSpace(first))
                {
                    _cachedLyric = first;
                    Current = Current with { LyricLine = first };
                    MediaChanged?.Invoke(Current);
                }
            }
        }
        catch { }
    }

    public async Task TogglePlayPauseAsync() { if (_manager?.GetCurrentSession() is { } s) { await s.TryTogglePlayPauseAsync(); await RefreshAsync(); } }
    public async Task NextAsync() { if (_manager?.GetCurrentSession() is { } s) { await s.TrySkipNextAsync(); await Task.Delay(120); await RefreshAsync(); } }
    public async Task PreviousAsync() { if (_manager?.GetCurrentSession() is { } s) { await s.TrySkipPreviousAsync(); await Task.Delay(120); await RefreshAsync(); } }
}

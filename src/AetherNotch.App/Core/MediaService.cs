using Windows.Media.Control;

namespace AetherNotch.App.Core;

public record MediaSnapshot(bool HasSession, bool IsPlaying, string Title, string Artist);

public sealed class MediaService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    public MediaSnapshot Current { get; private set; } = new(false, false, "", "");
    public event Action<MediaSnapshot>? MediaChanged;

    public async Task InitializeAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += async (_, _) => await RefreshAsync();
            await RefreshAsync();
        }
        catch { /* SMTC unavailable */ }
    }

    public async Task RefreshAsync()
    {
        var session = _manager?.GetCurrentSession();
        if (session == null)
        {
            Current = new(false, false, "", "");
            MediaChanged?.Invoke(Current);
            return;
        }
        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var pb = session.GetPlaybackInfo();
            bool playing = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            Current = new(!string.IsNullOrWhiteSpace(props.Title), playing, props.Title ?? "", props.Artist ?? "");
            MediaChanged?.Invoke(Current);
        }
        catch { }
    }

    public async Task TogglePlayPauseAsync() { if (_manager?.GetCurrentSession() is { } s) await s.TryTogglePlayPauseAsync(); }
    public async Task NextAsync() { if (_manager?.GetCurrentSession() is { } s) await s.TrySkipNextAsync(); }
    public async Task PreviousAsync() { if (_manager?.GetCurrentSession() is { } s) await s.TrySkipPreviousAsync(); }
}

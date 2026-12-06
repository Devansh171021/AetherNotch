namespace AetherNotch.App.Core;

public record AudioSessionItem(int ProcessId, string DisplayName, float Volume, bool IsMuted);
public record AudioOutputDevice(string Id, string FriendlyName, bool IsDefault);

/// <summary>
/// Core Audio facade for master volume, per-application audio mixer, and default output switching.
/// Wire to NAudio / CoreAudio COM interfaces for full per-app IAudioSessionManager2 control.
/// </summary>
public sealed class AudioMixerService : IDisposable
{
    public float MasterVolume { get; private set; } = 0.5f;
    public bool IsMuted { get; private set; }

    public void Initialize() { }
    public void SetMasterVolume(float scalar) => MasterVolume = Math.Clamp(scalar, 0f, 1f);
    public void ToggleMute() => IsMuted = !IsMuted;
    public IReadOnlyList<AudioSessionItem> GetActiveSessions() => Array.Empty<AudioSessionItem>();
    public IReadOnlyList<AudioOutputDevice> GetOutputDevices() => Array.Empty<AudioOutputDevice>();
    public void Dispose() { }
}

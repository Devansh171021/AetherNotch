using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace AetherNotch.App.Core;

public record AudioSessionItem(int ProcessId, string DisplayName, float Volume, bool IsMuted);
public record AudioOutputDevice(string Id, string FriendlyName, bool IsDefault);

/// <summary>
/// Real Windows Core Audio master volume, per-application mixer, and default output device switcher.
/// </summary>
public sealed class AudioMixerService : IDisposable
{
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private class PolicyConfigClientComObject { }

    [Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        int GetMixFormat(string pszDeviceName, out IntPtr ppFormat);
        int GetDeviceFormat(string pszDeviceName, bool bDefault, out IntPtr ppFormat);
        int ResetDeviceFormat(string pszDeviceName);
        int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        int GetProcessingPeriod(string pszDeviceName, bool bDefault, out long pmftDefaultPeriod, out long pmftMinimumPeriod);
        int SetProcessingPeriod(string pszDeviceName, ref long pmftPeriod);
        int GetShareMode(string pszDeviceName, out IntPtr pMode);
        int SetShareMode(string pszDeviceName, IntPtr mode);
        int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, out IntPtr pv);
        int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, int eRole);
    }

    private MMDeviceEnumerator? _enumerator;

    public void Initialize()
    {
        try { _enumerator = new MMDeviceEnumerator(); } catch { }
    }

    private MMDevice? GetDefaultDevice()
    {
        try { return _enumerator?.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); }
        catch { return null; }
    }

    public float MasterVolume
    {
        get
        {
            using var dev = GetDefaultDevice();
            return dev != null ? Math.Clamp(dev.AudioEndpointVolume.MasterVolumeLevelScalar, 0f, 1f) : 0.5f;
        }
    }

    public bool IsMuted
    {
        get
        {
            using var dev = GetDefaultDevice();
            return dev?.AudioEndpointVolume.Mute ?? false;
        }
    }

    public void SetMasterVolume(float scalar)
    {
        try
        {
            using var dev = GetDefaultDevice();
            if (dev == null) return;
            float clamped = Math.Clamp(scalar, 0f, 1f);
            dev.AudioEndpointVolume.MasterVolumeLevelScalar = clamped;
            if (clamped > 0.01f && dev.AudioEndpointVolume.Mute) dev.AudioEndpointVolume.Mute = false;
        }
        catch { }
    }

    public void ToggleMute()
    {
        try
        {
            using var dev = GetDefaultDevice();
            if (dev != null) dev.AudioEndpointVolume.Mute = !dev.AudioEndpointVolume.Mute;
        }
        catch { }
    }

    public IReadOnlyList<AudioSessionItem> GetActiveSessions()
    {
        var list = new List<AudioSessionItem>();
        try
        {
            using var dev = GetDefaultDevice();
            if (dev == null) return list;
            var sessions = dev.AudioSessionManager.Sessions;
            var seenPids = new HashSet<int>();
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                int pid = (int)s.GetProcessID;
                if (pid <= 0 || !seenPids.Add(pid)) continue;
                string name = s.DisplayName;
                if (string.IsNullOrWhiteSpace(name) || name.StartsWith("@"))
                {
                    try { name = Process.GetProcessById(pid).ProcessName; } catch { name = $"App #{pid}"; }
                }
                list.Add(new AudioSessionItem(pid, name, s.SimpleAudioVolume.Volume, s.SimpleAudioVolume.Mute));
            }
        }
        catch { }
        return list;
    }

    public void SetAppVolume(int processId, float scalar)
    {
        try
        {
            using var dev = GetDefaultDevice();
            if (dev == null) return;
            var sessions = dev.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if ((int)s.GetProcessID == processId)
                {
                    s.SimpleAudioVolume.Volume = Math.Clamp(scalar, 0f, 1f);
                    if (scalar > 0.01f && s.SimpleAudioVolume.Mute) s.SimpleAudioVolume.Mute = false;
                }
            }
        }
        catch { }
    }

    public void ToggleAppMute(int processId)
    {
        try
        {
            using var dev = GetDefaultDevice();
            if (dev == null) return;
            var sessions = dev.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if ((int)s.GetProcessID == processId)
                    s.SimpleAudioVolume.Mute = !s.SimpleAudioVolume.Mute;
            }
        }
        catch { }
    }

    public IReadOnlyList<AudioOutputDevice> GetOutputDevices()
    {
        var list = new List<AudioOutputDevice>();
        try
        {
            if (_enumerator == null) return list;
            using var def = GetDefaultDevice();
            string defId = def?.ID ?? "";
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                list.Add(new AudioOutputDevice(d.ID, d.FriendlyName, d.ID == defId));
                d.Dispose();
            }
        }
        catch { }
        return list;
    }

    public void SetDefaultOutputDevice(string deviceId)
    {
        try
        {
            var policy = (IPolicyConfig)new PolicyConfigClientComObject();
            policy.SetDefaultEndpoint(deviceId, 0); // eConsole
            policy.SetDefaultEndpoint(deviceId, 1); // eMultimedia
            policy.SetDefaultEndpoint(deviceId, 2); // eCommunications
            Marshal.ReleaseComObject(policy);
        }
        catch { }
    }

    public void Dispose()
    {
        _enumerator?.Dispose();
        _enumerator = null;
    }
}

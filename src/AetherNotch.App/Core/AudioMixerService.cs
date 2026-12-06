using System.Runtime.InteropServices;

namespace AetherNotch.App.Core;

public record AudioSessionItem(int ProcessId, string DisplayName, float Volume, bool IsMuted);
public record AudioOutputDevice(string Id, string FriendlyName, bool IsDefault);

/// <summary>
/// Direct Windows Core Audio COM interop (zero external NuGet dependencies)
/// for real master volume control, mute toggle, and volume sync.
/// </summary>
public sealed class AudioMixerService : IDisposable
{
    private const int CLSCTX_ALL = 23;
    private const int eRender = 0;
    private const int eConsole = 0;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr pNotify);
        int UnregisterControlChangeNotify(IntPtr pNotify);
        int GetChannelCount(out uint pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    }

    private IAudioEndpointVolume? _endpointVolume;

    public float MasterVolume
    {
        get
        {
            try
            {
                if (_endpointVolume != null && _endpointVolume.GetMasterVolumeLevelScalar(out float v) == 0)
                    return Math.Clamp(v, 0f, 1f);
            }
            catch { }
            return 0.5f;
        }
    }

    public bool IsMuted
    {
        get
        {
            try
            {
                if (_endpointVolume != null && _endpointVolume.GetMute(out bool m) == 0)
                    return m;
            }
            catch { }
            return false;
        }
    }

    public void Initialize()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            if (enumerator.GetDefaultAudioEndpoint(eRender, eConsole, out var device) == 0 && device != null)
            {
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                if (device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object obj) == 0)
                {
                    _endpointVolume = obj as IAudioEndpointVolume;
                }
                Marshal.ReleaseComObject(device);
            }
            Marshal.ReleaseComObject(enumerator);
        }
        catch { }
    }

    public void SetMasterVolume(float scalar)
    {
        try
        {
            if (_endpointVolume == null) return;
            Guid ctx = Guid.Empty;
            float clamped = Math.Clamp(scalar, 0f, 1f);
            _endpointVolume.SetMasterVolumeLevelScalar(clamped, ref ctx);
            if (clamped > 0.01f && IsMuted) _endpointVolume.SetMute(false, ref ctx);
        }
        catch { }
    }

    public void ToggleMute()
    {
        try
        {
            if (_endpointVolume == null) return;
            Guid ctx = Guid.Empty;
            _endpointVolume.SetMute(!IsMuted, ref ctx);
        }
        catch { }
    }

    public void Dispose()
    {
        if (_endpointVolume != null)
        {
            try { Marshal.ReleaseComObject(_endpointVolume); } catch { }
            _endpointVolume = null;
        }
    }
}

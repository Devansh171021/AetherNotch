using System.Runtime.InteropServices;

namespace AetherNotch.App.Core;

public record SystemStatsSnapshot(double CpuPercent, int RamPercent, double NetDownKBps, double NetUpKBps);

/// <summary>
/// Real Windows CPU (GetSystemTimes), RAM (GlobalMemoryStatusEx), and Network throughput (GetIfTable).
/// </summary>
public sealed class SystemTelemetryService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public uint Low; public uint High; public ulong ToUInt64() => ((ulong)High << 32) | Low; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength; public uint dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
    [DllImport("iphlpapi.dll")] private static extern uint GetIfTable(IntPtr pIfTable, ref uint pdwSize, bool bOrder);

    private ulong _prevIdle, _prevKernel, _prevUser;
    private ulong _prevInBytes, _prevOutBytes;
    private long _prevNetTick;
    private double _lastCpu, _lastDown, _lastUp;

    public SystemStatsSnapshot Sample()
    {
        // 1. CPU
        if (GetSystemTimes(out var ftIdle, out var ftKernel, out var ftUser))
        {
            ulong idle = ftIdle.ToUInt64(), kernel = ftKernel.ToUInt64(), user = ftUser.ToUInt64();
            if (_prevKernel != 0)
            {
                ulong dIdle = idle - _prevIdle;
                ulong dTotal = (kernel - _prevKernel) + (user - _prevUser);
                if (dTotal > 0) _lastCpu = Math.Clamp((dTotal - dIdle) * 100.0 / dTotal, 0.0, 100.0);
            }
            _prevIdle = idle; _prevKernel = kernel; _prevUser = user;
        }

        // 2. RAM
        var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref ms);

        // 3. Network bytes across active non-loopback interfaces
        try
        {
            uint size = 0;
            GetIfTable(IntPtr.Zero, ref size, false);
            if (size > 0)
            {
                IntPtr buf = Marshal.AllocHGlobal((int)size);
                try
                {
                    if (GetIfTable(buf, ref size, false) == 0)
                    {
                        int count = Marshal.ReadInt32(buf);
                        const int rowSize = 860; // sizeof(MIB_IFROW)
                        ulong inB = 0, outB = 0;
                        for (int i = 0; i < count; i++)
                        {
                            IntPtr row = IntPtr.Add(buf, 4 + i * rowSize);
                            uint ifType = (uint)Marshal.ReadInt32(row, 516);
                            uint operStatus = (uint)Marshal.ReadInt32(row, 536);
                            if (ifType != 24 && operStatus >= 4) // non-loopback & operational
                            {
                                inB += (uint)Marshal.ReadInt32(row, 540);
                                outB += (uint)Marshal.ReadInt32(row, 564);
                            }
                        }
                        long now = Environment.TickCount64;
                        if (_prevNetTick != 0 && now > _prevNetTick && inB >= _prevInBytes && outB >= _prevOutBytes)
                        {
                            double dt = (now - _prevNetTick) / 1000.0;
                            _lastDown = ((inB - _prevInBytes) / 1024.0) / dt;
                            _lastUp = ((outB - _prevOutBytes) / 1024.0) / dt;
                        }
                        _prevInBytes = inB; _prevOutBytes = outB; _prevNetTick = now;
                    }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
        }
        catch { }

        return new SystemStatsSnapshot(_lastCpu, (int)ms.dwMemoryLoad, _lastDown, _lastUp);
    }
}

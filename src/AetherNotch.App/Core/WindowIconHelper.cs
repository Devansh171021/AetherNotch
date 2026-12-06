using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace AetherNotch.App.Core;

public static class WindowIconHelper
{
    private const int WM_GETICON = 0x007F;
    private const int ICON_BIG = 1;
    private const int ICON_SMALL2 = 2;
    private const int GCLP_HICON = -14;

    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")] private static extern IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr ExtractAssociatedIcon(IntPtr hInst, System.Text.StringBuilder lpIconPath, out ushort lpiIcon);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    private static readonly Dictionary<uint, BitmapSource?> Cache = new();

    public static uint GetProcessId(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    public static BitmapSource? GetWindowIcon(IntPtr hwnd)
    {
        uint pid = GetProcessId(hwnd);
        if (pid != 0 && Cache.TryGetValue(pid, out var cached)) return cached;

        BitmapSource? result = null;
        try
        {
            IntPtr hIcon = IntPtr.Zero;
            SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(ICON_BIG), IntPtr.Zero, 2, 120, out hIcon);
            if (hIcon == IntPtr.Zero) SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(ICON_SMALL2), IntPtr.Zero, 2, 120, out hIcon);
            if (hIcon == IntPtr.Zero) hIcon = GetClassLongPtr(hwnd, GCLP_HICON);

            bool shouldDestroy = false;
            if (hIcon == IntPtr.Zero && pid != 0)
            {
                try
                {
                    string? exe = Process.GetProcessById((int)pid).MainModule?.FileName;
                    if (!string.IsNullOrEmpty(exe))
                    {
                        var sb = new System.Text.StringBuilder(exe, 260);
                        hIcon = ExtractAssociatedIcon(IntPtr.Zero, sb, out _);
                        shouldDestroy = hIcon != IntPtr.Zero;
                    }
                }
                catch { }
            }

            if (hIcon != IntPtr.Zero)
            {
                result = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(32, 32));
                result.Freeze();
                if (shouldDestroy) DestroyIcon(hIcon);
            }
        }
        catch { }

        if (pid != 0 && Cache.Count < 80) Cache[pid] = result;
        return result;
    }
}

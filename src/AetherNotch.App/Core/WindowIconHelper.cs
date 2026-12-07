using System.Diagnostics;
using System.IO;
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
    private static readonly Dictionary<string, string> Base64Cache = new(StringComparer.OrdinalIgnoreCase);

    public static uint GetProcessId(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    public static string? GetProcessExePath(uint pid)
    {
        if (pid == 0) return null;
        try { return Process.GetProcessById((int)pid).MainModule?.FileName; }
        catch { return null; }
    }

    public static BitmapSource? GetWindowIcon(IntPtr hwnd)
    {
        uint pid = GetProcessId(hwnd);
        if (pid != 0 && Cache.TryGetValue(pid, out var cached)) return cached;

        BitmapSource? result = null;
        try
        {
            IntPtr hIcon = IntPtr.Zero;
            bool shouldDestroy = false;

            // Prefer high-res associated exe icon first for crisp Hi-DPI dock rendering
            string? exe = GetProcessExePath(pid);
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
            {
                var sb = new System.Text.StringBuilder(exe, 260);
                hIcon = ExtractAssociatedIcon(IntPtr.Zero, sb, out _);
                shouldDestroy = hIcon != IntPtr.Zero;
            }

            if (hIcon == IntPtr.Zero) SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(ICON_BIG), IntPtr.Zero, 2, 120, out hIcon);
            if (hIcon == IntPtr.Zero) SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(ICON_SMALL2), IntPtr.Zero, 2, 120, out hIcon);
            if (hIcon == IntPtr.Zero) hIcon = GetClassLongPtr(hwnd, GCLP_HICON);

            if (hIcon != IntPtr.Zero)
            {
                result = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(64, 64));
                result.Freeze();
                if (shouldDestroy) DestroyIcon(hIcon);
            }
        }
        catch { }

        if (pid != 0 && Cache.Count < 120) Cache[pid] = result;
        return result;
    }

    public static string? GetWindowIconBase64(IntPtr hwnd)
    {
        uint pid = GetProcessId(hwnd);
        string key = GetProcessExePath(pid) ?? $"pid:{pid}";
        if (Base64Cache.TryGetValue(key, out string? b64)) return b64;

        var bmp = GetWindowIcon(hwnd);
        if (bmp == null) return null;
        string encoded = EncodeBitmapToDataUri(bmp);
        if (Base64Cache.Count < 160) Base64Cache[key] = encoded;
        return encoded;
    }

    public static string? GetIconBase64FromExePath(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return null;
        if (Base64Cache.TryGetValue(exePath, out string? b64)) return b64;
        try
        {
            var sb = new System.Text.StringBuilder(exePath, 260);
            IntPtr hIcon = ExtractAssociatedIcon(IntPtr.Zero, sb, out _);
            if (hIcon == IntPtr.Zero) return null;
            var bmp = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(64, 64));
            bmp.Freeze();
            DestroyIcon(hIcon);
            string encoded = EncodeBitmapToDataUri(bmp);
            if (Base64Cache.Count < 160) Base64Cache[exePath] = encoded;
            return encoded;
        }
        catch { return null; }
    }

    private static string EncodeBitmapToDataUri(BitmapSource bmp)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
    }
}

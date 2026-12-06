using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AetherNotch.App.UI;

/// <summary>
/// Pins a WPF widget window cleanly to the desktop wallpaper layer (HWND_BOTTOM)
/// so animated and audio-reactive widgets sit behind app windows without interfering.
/// </summary>
public static class DesktopWidgetHost
{
    private static readonly IntPtr HWND_BOTTOM = new(1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    public static void PinToDesktopLayer(Window widgetWindow)
    {
        IntPtr hwnd = new WindowInteropHelper(widgetWindow).Handle;
        SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
    }
}

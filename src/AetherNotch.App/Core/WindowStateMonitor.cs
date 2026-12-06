using System.Runtime.InteropServices;
using System.Text;

namespace AetherNotch.App.Core;

public enum NotchDisplayState
{
    CompactNotch,
    IdlePill,
    ExpandedHub,
    HiddenFullscreen
}

public sealed class WindowStateMonitor
{
    private const int QUNS_BUSY = 2;
    private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int pquns);

    public bool IsOnDesktop { get; private set; }
    public bool HasMaximizedWindow { get; private set; }
    public bool IsFullscreenAppActive { get; private set; }

    public NotchDisplayState Evaluate(
        IntPtr selfHwnd,
        bool isHovered,
        bool isPinned,
        bool shrinkOnMaximized,
        bool expandOnDesktop,
        bool hideOnFullscreen)
    {
        if (hideOnFullscreen && SHQueryUserNotificationState(out int state) == 0 &&
            (state == QUNS_RUNNING_D3D_FULL_SCREEN || state == QUNS_BUSY))
        {
            IsFullscreenAppActive = true;
            return NotchDisplayState.HiddenFullscreen;
        }
        IsFullscreenAppActive = false;

        IntPtr fg = GetForegroundWindow();
        if (fg != IntPtr.Zero && fg != selfHwnd)
        {
            var sb = new StringBuilder(128);
            GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();

            if (cls is "Progman" or "WorkerW")
            {
                IsOnDesktop = true;
                HasMaximizedWindow = false;
            }
            else if (cls is not ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow"))
            {
                IsOnDesktop = false;
                HasMaximizedWindow = IsZoomed(fg);
            }
        }

        if (isPinned || isHovered) return NotchDisplayState.ExpandedHub;
        if (IsOnDesktop && expandOnDesktop) return NotchDisplayState.ExpandedHub;
        if (HasMaximizedWindow && shrinkOnMaximized) return NotchDisplayState.CompactNotch;
        return NotchDisplayState.IdlePill;
    }
}

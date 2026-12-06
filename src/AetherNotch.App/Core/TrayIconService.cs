using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace AetherNotch.App.Core;

public sealed class TrayIconService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;

    public TrayIconService(Action onOpenControlCenter, Action onToggleIsland, Action onExit)
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Open Control Center", null, (_, _) => onOpenControlCenter());
        menu.Items.Add("Toggle Dynamic Island", null, (_, _) => onToggleIsland());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Exit AetherNotch", null, (_, _) => onExit());

        Drawing.Icon trayIcon = Drawing.SystemIcons.Application;
        try
        {
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                var extracted = Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (extracted != null) trayIcon = extracted;
            }
        }
        catch { }

        _notifyIcon = new WinForms.NotifyIcon
        {
            Text = "AetherNotch — Double-click to open Control Center",
            Icon = trayIcon,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => onOpenControlCenter();
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}

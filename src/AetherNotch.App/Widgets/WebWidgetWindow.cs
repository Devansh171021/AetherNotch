using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using AetherNotch.App.Core;

namespace AetherNotch.App.Widgets;

public sealed class WebWidgetWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WM_WINDOWPOSCHANGING = 0x0046;
    private static readonly IntPtr HWND_BOTTOM = new(1);

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int idx);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int idx, int val);

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS { public IntPtr hwnd; public IntPtr hwndInsertAfter; public int x; public int y; public int cx; public int cy; public uint flags; }

    public WidgetPlacement Placement { get; }
    private readonly WebView2 _webView;
    private readonly Border _dragStrip;
    private bool _ready;
    private bool _locked;

    public WebWidgetWindow(WidgetPlacement placement, string htmlPath, Action onMoved)
    {
        Placement = placement;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Left = placement.Left;
        Top = placement.Top;
        Width = placement.Width;
        Height = placement.Height;

        _webView = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.Transparent };

        _dragStrip = new Border
        {
            Height = 16,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255)),
            Cursor = Cursors.SizeAll
        };
        _dragStrip.MouseLeftButtonDown += (_, e) =>
        {
            if (!_locked && e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
                Placement.Left = Left;
                Placement.Top = Top;
                onMoved();
            }
        };

        var root = new Grid();
        root.Children.Add(_webView);
        root.Children.Add(_dragStrip);
        Content = root;

        Loaded += async (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
            try
            {
                string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "WebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, userData);
                await _webView.EnsureCoreWebView2Async(env);
                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                _webView.Source = new Uri(htmlPath);
                _webView.NavigationCompleted += (_, _) => _ready = true;
            }
            catch { }
        };
    }

    public void SetLocked(bool locked)
    {
        _locked = locked;
        _dragStrip.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, locked ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT));
    }

    public void PushTelemetry(object payload)
    {
        if (!_ready || _webView.CoreWebView2 == null) return;
        try
        {
            string json = JsonSerializer.Serialize(payload);
            _ = _webView.CoreWebView2.ExecuteScriptAsync($"window.onAetherUpdate && window.onAetherUpdate({json});");
        }
        catch { }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_WINDOWPOSCHANGING)
        {
            var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
            pos.hwndInsertAfter = HWND_BOTTOM;
            Marshal.StructureToPtr(pos, lParam, true);
        }
        return IntPtr.Zero;
    }
}

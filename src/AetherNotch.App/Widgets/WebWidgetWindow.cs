using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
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
    private const int WM_NCLBUTTONDOWN = 0x00A1;
    private static readonly IntPtr HTCAPTION = new(2);
    private static readonly IntPtr HWND_BOTTOM = new(1);

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int idx);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int idx, int val);
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS { public IntPtr hwnd; public IntPtr hwndInsertAfter; public int x; public int y; public int cx; public int cy; public uint flags; }

    private const string DragBridgeScript = """
(() => {
  window.__aetherLocked = false;
  window.__setAetherLocked = (locked) => {
    window.__aetherLocked = !!locked;
    const bar = document.getElementById('__aether_dragbar');
    if (bar) bar.style.display = locked ? 'none' : 'flex';
    document.body.style.cursor = locked ? 'default' : 'grab';
  };
  const mountBar = () => {
    if (!document.body || document.getElementById('__aether_dragbar')) return;
    document.body.style.cursor = 'grab';
    const bar = document.createElement('div');
    bar.id = '__aether_dragbar';
    bar.style.cssText = 'position:fixed;top:6px;right:8px;z-index:99999;display:flex;align-items:center;gap:4px;opacity:0;transition:opacity 0.16s ease;pointer-events:auto;';
    bar.innerHTML = '<span id="__aether_move" title="Drag widget" style="padding:2px 7px;border-radius:99px;background:rgba(15,17,22,0.82);border:1px solid rgba(255,255,255,0.18);color:#f3f4f6;font-size:10px;font-weight:600;cursor:grab;letter-spacing:0.3px;">⋮⋮ Move</span>'
      + '<button id="__aether_close" title="Remove widget" style="width:20px;height:20px;border-radius:99px;border:1px solid rgba(255,255,255,0.18);background:rgba(15,17,22,0.82);color:#fca5a5;font-size:11px;line-height:1;cursor:pointer;display:flex;align-items:center;justify-content:center;">✕</button>';
    document.body.appendChild(bar);
    document.addEventListener('mouseenter', () => { if (!window.__aetherLocked) bar.style.opacity = '1'; });
    document.addEventListener('mouseleave', () => { bar.style.opacity = '0'; });
    document.getElementById('__aether_close').addEventListener('click', (e) => {
      e.stopPropagation();
      window.chrome?.webview?.postMessage(JSON.stringify({ cmd: 'close' }));
    });
    document.addEventListener('mousedown', (e) => {
      if (window.__aetherLocked || e.button !== 0) return;
      const tag = (e.target && e.target.tagName) ? e.target.tagName.toLowerCase() : '';
      if (['input', 'textarea', 'button', 'a', 'select', 'option'].includes(tag)) return;
      if (e.target && e.target.id === '__aether_close') return;
      e.preventDefault();
      window.chrome?.webview?.postMessage(JSON.stringify({ cmd: 'dragStart' }));
    }, true);
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', mountBar);
  else mountBar();
})();
""";

    public WidgetPlacement Placement { get; }
    private readonly WebView2 _webView;
    private readonly Action _onMoved;
    private readonly Action _onCloseRequested;
    private bool _ready;
    private bool _locked;
    private bool _dragging;

    public WebWidgetWindow(WidgetPlacement placement, string htmlPath, Action onMoved, Action onCloseRequested)
    {
        Placement = placement;
        _onMoved = onMoved;
        _onCloseRequested = onCloseRequested;

        Title = "";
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
        Content = _webView;

        Loaded += async (_, _) =>
        {
            GlassBackdrop.ApplyToolWindowStyle(this);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
            try
            {
                string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherNotch", "WebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, userData);
                await _webView.EnsureCoreWebView2Async(env);
                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(DragBridgeScript);
                _webView.CoreWebView2.WebMessageReceived += OnWebMessage;
                _webView.Source = new Uri(htmlPath);
                _webView.NavigationCompleted += (_, _) =>
                {
                    _ready = true;
                    PushLockStateToJs();
                };
            }
            catch (Exception ex) { App.LogError("WebWidgetInit", ex); }
        };
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            string cmd = doc.RootElement.GetProperty("cmd").GetString() ?? "";
            if (cmd == "dragStart" && !_locked)
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                _dragging = true;
                ReleaseCapture();
                SendMessage(hwnd, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
                _dragging = false;
                Placement.Left = Left;
                Placement.Top = Top;
                _onMoved();
            }
            else if (cmd == "close")
            {
                _onCloseRequested();
            }
        }
        catch { }
    }

    public void SetLocked(bool locked)
    {
        _locked = locked;
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, locked ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT));
        }
        PushLockStateToJs();
    }

    private void PushLockStateToJs()
    {
        if (!_ready || _webView.CoreWebView2 == null) return;
        try { _ = _webView.CoreWebView2.ExecuteScriptAsync($"window.__setAetherLocked && window.__setAetherLocked({(_locked ? "true" : "false")});"); }
        catch { }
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
        if (msg == WM_WINDOWPOSCHANGING && !_dragging)
        {
            var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
            pos.hwndInsertAfter = HWND_BOTTOM;
            Marshal.StructureToPtr(pos, lParam, true);
        }
        return IntPtr.Zero;
    }
}

using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public partial class NotchWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _stateTimer;
    private GlobalHotkeyManager? _hotkeys;
    private bool _hovered;
    private bool _pinned;
    private NotchDisplayState _currentState = NotchDisplayState.IdlePill;

    public NotchWindow(App app)
    {
        InitializeComponent();
        _app = app;
        Loaded += OnLoaded;

        _stateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _stateTimer.Tick += (_, _) => EvaluateState();
        _stateTimer.Start();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        _hotkeys = new GlobalHotkeyManager(hwnd);
        // Ctrl+Alt+N pins the Bento Hub open
        _hotkeys.Register(GlobalHotkeyManager.MOD_CONTROL | GlobalHotkeyManager.MOD_ALT, 0x4E, () =>
        {
            _pinned = !_pinned;
            EvaluateState();
        });
        // Alt+Space opens the Universal Search & Math/Unit Launcher
        _hotkeys.Register(GlobalHotkeyManager.MOD_ALT, 0x20, () => _app.ToggleLauncher());
        CenterTop(10);
    }

    private void OnShellMouseEnter(object sender, MouseEventArgs e) { _hovered = true; EvaluateState(); }
    private void OnShellMouseLeave(object sender, MouseEventArgs e) { _hovered = false; EvaluateState(); }

    private void EvaluateState()
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var next = _app.WindowMonitor.Evaluate(
            hwnd, _hovered, _pinned,
            shrinkOnMaximized: true, expandOnDesktop: true, hideOnFullscreen: true);

        CollapsedLabel.Text = _app.MediaService.Current.HasSession
            ? _app.MediaService.Current.Title
            : DateTime.Now.ToString("HH:mm");

        if (next == _currentState) return;
        _currentState = next;

        if (next == NotchDisplayState.HiddenFullscreen) { Hide(); return; }
        if (!IsVisible) Show();

        switch (next)
        {
            case NotchDisplayState.CompactNotch:
                AnimateShell(128, 18, 0, new CornerRadius(0, 0, 10, 10));
                break;
            case NotchDisplayState.ExpandedHub:
                AnimateShell(580, 276, 10, new CornerRadius(22));
                break;
            default:
                AnimateShell(220, 34, 10, new CornerRadius(17));
                break;
        }
    }

    private void AnimateShell(double targetW, double targetH, double targetTop, CornerRadius radius)
    {
        RootShell.CornerRadius = radius;
        double targetLeft = (SystemParameters.PrimaryScreenWidth - targetW) / 2.0;
        var dur = TimeSpan.FromMilliseconds(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        BeginAnimation(WidthProperty, new DoubleAnimation(targetW, dur) { EasingFunction = ease });
        BeginAnimation(HeightProperty, new DoubleAnimation(targetH, dur) { EasingFunction = ease });
        BeginAnimation(LeftProperty, new DoubleAnimation(targetLeft, dur) { EasingFunction = ease });
        BeginAnimation(TopProperty, new DoubleAnimation(targetTop, dur) { EasingFunction = ease });
    }

    private void CenterTop(double top)
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = top;
    }
}

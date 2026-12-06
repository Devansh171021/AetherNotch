using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace AetherNotch.App.UI;

public partial class DesktopWidgetWindow : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _timer;

    public DesktopWidgetWindow(App app)
    {
        InitializeComponent();
        _app = app;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            WidgetClock.Text = DateTime.Now.ToString("HH:mm");
            WidgetDate.Text = DateTime.Now.ToString("dddd, MMM d");
            WidgetTrack.Text = _app.MediaService.Current.HasSession ? $"♪ {_app.MediaService.Current.Title}" : "AetherNotch Desktop";
        };
        _timer.Start();
    }

    private void OnDragWidget(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public partial class QuickSettingsFlyout : Window
{
    private readonly App _app;
    private bool _syncing;

    public QuickSettingsFlyout(App app)
    {
        _app = app;
        InitializeComponent();
        Loaded += (_, _) => GlassBackdrop.ApplyToolWindowStyle(this);
        Deactivated += (_, _) => Hide();
    }

    public void ShowAnchored(bool taskbarAtTop)
    {
        RefreshState();
        Left = SystemParameters.PrimaryScreenWidth - Width - 16;
        Top = taskbarAtTop ? 64 : SystemParameters.PrimaryScreenHeight - Height - 66;
        Show();
        Activate();
    }

    private void RefreshState()
    {
        _syncing = true;
        int pct = (int)Math.Round(_app.AudioMixer.MasterVolume * 100);
        QsVolSlider.Value = pct;
        QsVolPct.Text = _app.AudioMixer.IsMuted ? "Mute" : $"{pct}%";
        QsMuteBtn.Content = _app.AudioMixer.IsMuted ? "\uE74F" : "\uE767";
        QsCoffeeBtn.Content = _app.SystemServices.CoffeeEnabled ? "Coffee: ON" : "Coffee: OFF";
        _syncing = false;

        QsOutputList.Children.Clear();
        foreach (var d in _app.AudioMixer.GetOutputDevices())
        {
            var b = new Button
            {
                Content = (d.IsDefault ? "● " : "") + d.FriendlyName,
                Style = (Style)FindResource("QsBtn"),
                Margin = new Thickness(0, 0, 0, 4),
                Padding = new Thickness(8, 4, 8, 4),
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            string id = d.Id;
            b.Click += (_, _) => { _app.AudioMixer.SetDefaultOutputDevice(id); RefreshState(); };
            QsOutputList.Children.Add(b);
        }
    }

    private void OnVolChanged(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || _app == null || QsVolPct == null) return;
        int pct = (int)Math.Round(e.NewValue);
        QsVolPct.Text = $"{pct}%";
        _app.AudioMixer.SetMasterVolume(pct / 100f);
    }

    private void OnMuteClick(object s, RoutedEventArgs e) { _app.AudioMixer.ToggleMute(); RefreshState(); }
    private void OnWifiClick(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("ms-settings:network-wifi") { UseShellExecute = true });
    private void OnBluetoothClick(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
    private void OnNightLightClick(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("ms-settings:nightlight") { UseShellExecute = true });
    private void OnCoffeeClick(object s, RoutedEventArgs e) { _app.SystemServices.SetCoffeeMode(!_app.SystemServices.CoffeeEnabled); RefreshState(); }
    private void OnOpenControlCenter(object s, RoutedEventArgs e) { Hide(); _app.ShowControlCenter(); }
}

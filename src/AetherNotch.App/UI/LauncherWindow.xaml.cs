using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AetherNotch.App.Core;

namespace AetherNotch.App.UI;

public partial class LauncherWindow : Window
{
    private readonly App _app;

    public LauncherWindow(App app)
    {
        _app = app;
        InitializeComponent();
        Loaded += (_, _) => GlassBackdrop.ApplyToolWindowStyle(this);
        Deactivated += (_, _) => Hide();
    }

    public void ShowCentered()
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
        Top = SystemParameters.PrimaryScreenHeight * 0.22;
        Show();
        Activate();
        QueryBox.Focus();
        QueryBox.SelectAll();
    }

    private void OnQueryChanged(object sender, TextChangedEventArgs e)
    {
        string q = QueryBox.Text.Trim();
        if (string.IsNullOrEmpty(q))
        {
            ResultHint.Text = "Type apps, files, or math expressions (e.g. 128 * 4.5)";
            return;
        }
        try
        {
            var val = new DataTable().Compute(q, null);
            ResultHint.Text = $"= {val}  (Press Enter to copy)";
        }
        catch
        {
            ResultHint.Text = $"Search apps & files for '{q}'";
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Hide();
        else if (e.Key == Key.Enter && ResultHint.Text.StartsWith("= "))
        {
            string val = ResultHint.Text[2..].Split("  ")[0];
            Clipboard.SetText(val);
            Hide();
        }
    }
}

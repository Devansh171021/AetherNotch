using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AetherNotch.App.Core;
using AetherNotch.App.Widgets;

namespace AetherNotch.App.UI;

public partial class ControlCenterWindow : Window
{
    private readonly App _app;
    private bool _loading = true;
    private bool _allowClose;

    public ControlCenterWindow(App app)
    {
        _app = app;
        InitializeComponent();
        Loaded += (_, _) =>
        {
            GlassBackdrop.ApplyWindows11Acrylic(this, darkMode: true, useMica: true);
            SyncControlsFromConfig();
            BuildWidgetsGallery();
            _ = LoadPluginStoreAsync();
            SelectPage(0);
            _loading = false;
        };
        Closing += (_, e) =>
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    public void ForceClose() { _allowClose = true; Close(); }

    private void SyncControlsFromConfig()
    {
        var c = _app.Config;
        ChkEnableIsland.IsChecked = c.EnableDynamicIsland;
        ChkEnableTaskbar.IsChecked = c.EnableCustomTaskbar;
        ChkTaskbarEnabled2.IsChecked = c.EnableCustomTaskbar;
        ChkHideNativeTb.IsChecked = c.HideNativeTaskbar;
        ChkMaxNotch.IsChecked = c.ShrinkOnMaximized;
        ChkDesktopExpand.IsChecked = c.ExpandOnDesktop;
        ChkHideFullscreen.IsChecked = c.HideOnFullscreen;
        ChkLockWidgets.IsChecked = c.WidgetsLocked;
        SldTbHeight.Value = c.TaskbarHeight;
        SldTbRadius.Value = c.TaskbarCornerRadius;
        SldTbOpacity.Value = c.TaskbarOpacity;
    }

    private void SelectPage(int idx)
    {
        UIElement[] pages = { PageOverview, PageIsland, PageWidgets, PageTaskbar, PagePlugins, PageKeys };
        Button[] navs = { NavOverview, NavIsland, NavWidgets, NavTaskbar, NavPlugins, NavKeys };
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].Visibility = i == idx ? Visibility.Visible : Visibility.Collapsed;
            navs[i].Background = i == idx ? new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)) : Brushes.Transparent;
            navs[i].Foreground = i == idx ? Brushes.White : new SolidColorBrush(Color.FromRgb(180, 188, 208));
        }
    }

    private void BuildWidgetsGallery()
    {
        WidgetsGallery.Children.Clear();
        foreach (var w in WidgetCatalog.BuiltIn)
        {
            bool active = _app.WidgetManager.IsWidgetActive(w.Id);
            var card = new Border
            {
                Width = 205,
                Margin = new Thickness(0, 0, 12, 12),
                Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(active ? _app.ThemeManager.Current.Accent : Color.FromArgb(35, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14)
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = w.Category.ToUpperInvariant(), FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("IslandAccentBrush") });
            stack.Children.Add(new TextBlock { Text = w.Name, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 3, 0, 4) });
            stack.Children.Add(new TextBlock { Text = w.Description, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), TextWrapping = TextWrapping.Wrap, Height = 36 });

            var btn = new Button
            {
                Content = active ? "Remove from Desktop" : "Add to Desktop",
                Style = (Style)FindResource(active ? "ActionBtn" : "PrimaryBtn"),
                Margin = new Thickness(0, 10, 0, 0)
            };
            string widgetId = w.Id;
            btn.Click += (_, _) => { _app.WidgetManager.ToggleWidget(widgetId); BuildWidgetsGallery();
            _ = LoadPluginStoreAsync(); };
            stack.Children.Add(btn);

            card.Child = stack;
            WidgetsGallery.Children.Add(card);
        }
    }

    private void OnNavClick(object s, RoutedEventArgs e) { if (s is Button b && int.TryParse(b.Tag?.ToString(), out int i)) SelectPage(i); }
    private void OnJumpWidgets(object s, RoutedEventArgs e) => SelectPage(2);
    private void OnQuitApp(object s, RoutedEventArgs e) { ForceClose(); Application.Current.Shutdown(); }

    private void OnMasterToggle(object s, RoutedEventArgs e)
    {
        if (_loading) return;
        _app.Config.EnableDynamicIsland = ChkEnableIsland.IsChecked == true;
        _app.Config.EnableCustomTaskbar = ChkEnableTaskbar.IsChecked == true;
        ChkTaskbarEnabled2.IsChecked = _app.Config.EnableCustomTaskbar;
        _app.Config.Save();
        _app.ApplyModuleVisibility();
    }

    private void OnTaskbarMaster2(object s, RoutedEventArgs e)
    {
        if (_loading) return;
        _app.Config.EnableCustomTaskbar = ChkTaskbarEnabled2.IsChecked == true;
        ChkEnableTaskbar.IsChecked = _app.Config.EnableCustomTaskbar;
        _app.Config.Save();
        _app.ApplyModuleVisibility();
    }

    private void OnIslandOptChanged(object s, RoutedEventArgs e)
    {
        if (_loading) return;
        _app.Config.ShrinkOnMaximized = ChkMaxNotch.IsChecked == true;
        _app.Config.ExpandOnDesktop = ChkDesktopExpand.IsChecked == true;
        _app.Config.HideOnFullscreen = ChkHideFullscreen.IsChecked == true;
        _app.Config.Save();
    }

    private void OnShapeClick(object s, RoutedEventArgs e) { if (s is Button b && b.Tag is string sh) { _app.Config.CompactNotchShape = sh; _app.Config.Save(); } }

    private void OnThemeClick(object s, RoutedEventArgs e)
    {
        if (s is Button b && b.Tag is string key)
        {
            _app.Config.ThemePreset = key;
            _app.Config.UseWallpaperAccent = false;
            _app.Config.Save();
            _app.ThemeManager.ApplyPreset(key);
        }
    }

    private void OnAutoAccentClick(object s, RoutedEventArgs e)
    {
        _app.Config.UseWallpaperAccent = true;
        _app.Config.Save();
        _app.ThemeManager.ApplyWallpaperAccent();
    }

    private void OnLockWidgetsChanged(object s, RoutedEventArgs e)
    {
        if (!_loading) _app.WidgetManager.SetAllLocked(ChkLockWidgets.IsChecked == true);
    }

    private void OnTaskbarOptChanged(object s, RoutedEventArgs e)
    {
        if (_loading || _app.TaskbarWindow == null) return;
        _app.Config.HideNativeTaskbar = ChkHideNativeTb.IsChecked == true;
        _app.Config.Save();
        _app.SyncTaskbarFromConfig();
    }

    private void OnTbStyleClick(object s, RoutedEventArgs e) { if (s is Button b && b.Tag is string st) { _app.Config.TaskbarStyle = st; _app.Config.Save(); _app.SyncTaskbarFromConfig(); } }
    private void OnTbEdgeClick(object s, RoutedEventArgs e) { if (s is Button b && b.Tag is string ed) { _app.Config.TaskbarEdge = ed; _app.Config.Save(); _app.SyncTaskbarFromConfig(); } }
    private void OnTbSlider(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _app.Config.TaskbarHeight = SldTbHeight.Value;
        _app.Config.TaskbarCornerRadius = SldTbRadius.Value;
        _app.Config.TaskbarOpacity = SldTbOpacity.Value;
        _app.Config.Save();
        _app.SyncTaskbarFromConfig();
    }

    private void OnOpenWidgetsFolder(object s, RoutedEventArgs e) { Directory.CreateDirectory(WidgetCatalog.WidgetsDir); Process.Start(new ProcessStartInfo(WidgetCatalog.WidgetsDir) { UseShellExecute = true }); }
    private void OnOpenPluginsFolder(object s, RoutedEventArgs e)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AetherNotch", "plugins");
        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
    }
    private async void OnRefreshPluginStore(object s, RoutedEventArgs e) => await LoadPluginStoreAsync();

    private async Task LoadPluginStoreAsync()
    {
        PluginStoreGallery.Children.Clear();
        var entries = await _app.PluginHost.FetchGitHubRegistryAsync();
        foreach (var entry in entries)
        {
            bool installed = _app.PluginHost.LoadedPlugins.Any(p => p.Id == entry.Id);
            var card = new Border
            {
                Width = 220,
                Margin = new Thickness(0, 0, 12, 12),
                Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(installed ? _app.ThemeManager.Current.Accent : Color.FromArgb(35, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14)
            };
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = $"{entry.Category.ToUpperInvariant()} • v{entry.Version}", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("IslandAccentBrush") });
            st.Children.Add(new TextBlock { Text = entry.Name, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 3, 0, 2) });
            st.Children.Add(new TextBlock { Text = $"By {entry.Author}", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
            string perms = entry.Permissions.Count > 0 ? "Perms: " + string.Join(", ", entry.Permissions) : "Perms: none";
            st.Children.Add(new TextBlock { Text = perms, FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)), Margin = new Thickness(0, 6, 0, 10) });

            var btn = new Button
            {
                Content = installed ? "Installed ✓" : "Install Plugin",
                Style = (Style)FindResource(installed ? "ActionBtn" : "PrimaryBtn")
            };
            var target = entry;
            btn.Click += async (_, _) =>
            {
                btn.Content = "Installing...";
                await _app.PluginHost.InstallFromRegistryAsync(target);
                await LoadPluginStoreAsync();
            };
            st.Children.Add(btn);
            card.Child = st;
            PluginStoreGallery.Children.Add(card);
        }
    }
}

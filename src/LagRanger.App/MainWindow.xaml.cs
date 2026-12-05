using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Controls;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App;

/// <summary>
/// The main window, in the Pixel Posse family layout: program name top left, Online/Offline with the gear next
/// to it, tabs in the sidebar, the page in the middle, and Nigel in his own column at the bottom right.
/// A window taller than wide turns the sidebar into a top bar. A narrow window lets Nigel step out.
/// </summary>
public partial class MainWindow : Window
{
    private const double NigelColumnWidth = 300;
    private const double MinPageWidth = 520;
    private bool _tall;

    public MainWindow()
    {
        InitializeComponent();
        Theme.Attach(this);
        PlaceOnPrimaryScreen();

        RunTab.Content = TabText("", PageId.RunCheck);
        WatchTab.Content = TabText("", PageId.LagWatch);
        ServersTab.Content = TabText("", PageId.GameServers);
        AppsTab.Content = TabText("", PageId.WhatUsesMyInternet);
        LinkTab.Content = TabText("", PageId.MyConnection);
        FixTab.Content = TabText("", PageId.FixProblems);
        RunTab.ToolTip = Pages.Help(PageId.RunCheck);
        WatchTab.ToolTip = Pages.Help(PageId.LagWatch);
        ServersTab.ToolTip = Pages.Help(PageId.GameServers);
        AppsTab.ToolTip = Pages.Help(PageId.WhatUsesMyInternet);
        LinkTab.ToolTip = Pages.Help(PageId.MyConnection);
        FixTab.ToolTip = Pages.Help(PageId.FixProblems);
        VersionText.Text = "Version " + AppInfo.Version;

        RunPage.AskToGoOnline = AskToGoOnline;
        RunPage.Say += Nigel.Say;
        RunPage.FixRequested += OnFix;
        FixPage.FixRequested += OnFix;
        AppsPage.Say += Nigel.Say;
        WatchPage.Say += Nigel.Say;
        WatchPage.AskToGoOnline = AskToGoOnline;
        ServersPage.Say += Nigel.Say;
        ServersPage.AskToGoOnline = AskToGoOnline;
        Closing += (_, _) => WatchPage.StopWatching();
        RunPage.Driving += _ => UpdateNigel();
        // Cards use the full page width (up to 900), so every page lines up and long names wrap.
        Scroller.ScrollChanged += (_, e) => { if (e.ViewportWidthChange != 0) FitPageWidth(); };
        LinkPage.LastResult = () => RunPage.LastResult;

        Online.Changed += UpdateOnline;
        Theme.Changed += UpdateMenuTexts;
        HolidayCostume.Changed += UpdateMenuTexts;
        UpdateOnline();
        UpdateMenuTexts();

        Loaded += async (_, _) =>
        {
            Log.Info("window", $"Open, {(int)ActualWidth}x{(int)ActualHeight}, theme {(Theme.IsLight ? "light" : "dark")}, holiday {HolidayCostume.Current}");
            if (ScreenshotFolder is not null) await TakeScreenshotsAsync(ScreenshotFolder);
            else if (SelfTestFolder is not null) await RunSelfTestAsync(SelfTestFolder);
            else await StartUpdateChecksAsync();
        };
    }

    /// <summary>Tab content: icon plus title. The title wraps when the sidebar is too narrow for it.</summary>
    private static Grid TabText(string glyph, PageId page)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var icon = new TextBlock
        {
            Text = glyph, FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), FontSize = 15,
            Margin = new Thickness(0, 2, 12, 0), VerticalAlignment = VerticalAlignment.Top, TextWrapping = TextWrapping.NoWrap,
        };
        var text = new TextBlock { Text = Pages.Title(page), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(text, 1);
        grid.Children.Add(icon);
        grid.Children.Add(text);
        foreach (TextBlock t in grid.Children)
            t.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(RadioButton), 1),
            });
        return grid;
    }

    /// <summary>
    /// Family rule: open on the primary display, centered, at a size that fits it. A vertical (tall) primary
    /// display gets a tall window.
    /// </summary>
    private void PlaceOnPrimaryScreen()
    {
        var area = SystemParameters.WorkArea; // the primary display, without the taskbar
        var tallScreen = area.Height > area.Width;
        Width = Math.Max(MinWidth, Math.Min(tallScreen ? area.Width * 0.92 : 1320, area.Width * 0.92));
        Height = Math.Max(MinHeight, Math.Min(tallScreen ? area.Height * 0.85 : 860, area.Height * 0.92));
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    // ---------------- Layout ----------------

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var tall = e.NewSize.Height > e.NewSize.Width;
        if (tall != _tall || !IsLoaded) SetTall(tall);
        Nigel.FitTo(e.NewSize.Height);
        UpdateNigel();
    }

    /// <summary>Taller than wide: the sidebar becomes a top bar, and the tabs go side by side.</summary>
    private void SetTall(bool tall)
    {
        _tall = tall;
        BrandHolder.Content = TopBrandHolder.Content = TabsHolder.Content = TopTabsHolder.Content = null;
        if (tall)
        {
            TopBrandHolder.Content = Brand;
            TopTabsHolder.Content = Tabs;
            Tabs.Orientation = Orientation.Horizontal;
            Tabs.ItemWidth = double.NaN; // six tabs: they wrap to a second row on a narrow tall window
            foreach (RadioButton tab in Tabs.Children) tab.Margin = new Thickness(0, 0, 8, 6);
            SideColumn.Width = new GridLength(0);
            Grid.SetColumn(Sidebar, 0);
            Grid.SetColumnSpan(Sidebar, 2);
            Grid.SetRowSpan(Sidebar, 1);
            Sidebar.BorderThickness = new Thickness(0, 0, 0, 1);
            Grid.SetRow(Main, 1);
            Grid.SetRowSpan(Main, 1);
            Grid.SetColumn(Main, 0);
            Grid.SetColumnSpan(Main, 2);
            SideDock.Visibility = Visibility.Collapsed;
            TopBar.Visibility = Visibility.Visible;
        }
        else
        {
            BrandHolder.Content = Brand;
            TabsHolder.Content = Tabs;
            Tabs.Orientation = Orientation.Vertical;
            foreach (RadioButton tab in Tabs.Children) tab.Margin = new Thickness(0, 0, 0, 6);
            SideColumn.Width = new GridLength(260);
            Tabs.ItemWidth = 260 - SideDock.Margin.Left - SideDock.Margin.Right; // tabs use the full sidebar width
            Grid.SetColumnSpan(Sidebar, 1);
            Grid.SetRowSpan(Sidebar, 2);
            Sidebar.BorderThickness = new Thickness(0, 0, 1, 0);
            Grid.SetRow(Main, 0);
            Grid.SetRowSpan(Main, 2);
            Grid.SetColumn(Main, 1);
            Grid.SetColumnSpan(Main, 1);
            TopBar.Visibility = Visibility.Collapsed;
            SideDock.Visibility = Visibility.Visible;
        }
    }

    /// <summary>When the page gets too narrow, Nigel steps out of the way (his column closes).</summary>
    private void Main_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateNigel();

    /// <summary>A fix button on the result: open the page that helps. Lag Ranger itself changes nothing.</summary>
    private void OnFix(FixAction action)
    {
        Log.Info("fix", $"Button: {action}");
        switch (action)
        {
            case FixAction.OpenWiFiSettings: OpenSettingsPage("ms-settings:network-wifi"); break;
            case FixAction.OpenNetworkSettings: OpenSettingsPage("ms-settings:network-status"); break;
            case FixAction.OpenAppsPage: AppsTab.IsChecked = true; break;
            case FixAction.GoOnline: AskToGoOnline(); break;
            case FixAction.MeasureApps: AppsTab.IsChecked = true; AppsPage.MeasureWithAdmin(); break;
            case FixAction.RunCheck: RunTab.IsChecked = true; break;
            case FixAction.OpenConnectionPage: LinkTab.IsChecked = true; break;
        }
    }

    public static void OpenSettingsPage(string uri)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { Log.Warn("fix", ex.Message); }
    }

    private void FitPageWidth()
    {
        var margin = PageHost.Margin.Left + PageHost.Margin.Right;
        PageHost.Width = Math.Max(0, Math.Min(PageHost.MaxWidth, Scroller.ViewportWidth - margin));
    }

    private void UpdateNigel()
    {
        var column = Math.Max(NigelColumnWidth, Nigel.SpriteWidth + 40);
        var room = Main.ActualWidth - column >= MinPageWidth;
        NigelColumn.Width = new GridLength(room ? column : 0);
        // While the check runs, Nigel is in the jeep: his corner stays empty (the column keeps its width).
        Nigel.Visibility = !room ? Visibility.Collapsed : RunPage.IsDriving ? Visibility.Hidden : Visibility.Visible;
    }

    // ---------------- Tabs ----------------

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || RunPage is null) return;
        RunPage.Visibility = RunTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        WatchPage.Visibility = WatchTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        AppsPage.Visibility = AppsTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ServersPage.Visibility = ServersTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        LinkPage.Visibility = LinkTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        FixPage.Visibility = FixTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        Scroller.ScrollToTop();
    }

    // ---------------- Online / Offline ----------------

    private void UpdateOnline()
    {
        var on = Online.IsOn;
        OnlineText.Text = on ? "Online" : "Offline";
        OnlineButton.SetResourceReference(ForegroundProperty, on ? "GoodBrush" : "BadBrush");
        OnlineButton.SetResourceReference(BackgroundProperty, on ? "GoodTagBrush" : "BadTagBrush");
        OnlineButton.SetResourceReference(BorderBrushProperty, on ? "GoodBrush" : "BadBrush");
        OnlineButton.ToolTip = on
            ? "Online: Run Check pings your router and two big internet servers (Cloudflare and Google) and can run the speed test; Lag Watch and Game Server Ping can reach the internet. Click to go offline."
            : "Offline: Lag Ranger talks only to your own router. Click to go online for the full check.";
    }

    private void Online_Click(object sender, RoutedEventArgs e)
    {
        if (Online.IsOn) Online.Set(false);
        else AskToGoOnline();
    }

    /// <summary>The user decides before Lag Ranger uses the internet. Returns true when online.</summary>
    public bool AskToGoOnline()
    {
        if (Online.IsOn) return true;
        var choice = LagDialog.Show(this, "Go online?",
            "For the full check, Lag Ranger sends small pings to two big public servers (Cloudflare 1.1.1.1 and Google 8.8.8.8) " +
            "and, if you want, downloads and uploads test data with Cloudflare's speed test. Lag Watch pings 1.1.1.1 once a second " +
            "while it runs. Game Server Ping connects to Amazon Web Services region addresses to time them.\n\n" +
            "When you start Lag Ranger online, it also asks GitHub if there is a new version.\n\n" +
            "It sends nothing about you: no name, no PC name, no list of programs.",
            new[] { "Go Online", "Stay Offline" });
        if (choice == DialogChoice.First) Online.Set(true);
        return Online.IsOn;
    }

    // ---------------- Settings menu ----------------

    private void Gear_Click(object sender, RoutedEventArgs e) => SettingsMenu.IsOpen = !SettingsMenu.IsOpen;

    // ---------------- Updates (family rule 14) ----------------

    private ProgramRelease? _newRelease;
    private bool _updating;

    /// <summary>After an update: close the old copy and say hello. When online: one quiet check at start.</summary>
    private async Task StartUpdateChecksAsync()
    {
        if (ProgramUpdate.JustUpdated)
        {
            ProgramUpdate.CleanUpAfterUpdate(); // first, so the old copy closes while the pop-up is open
            ShowWhatsNewAfterUpdate();
            Nigel.Say($"Fresh as a daisy! I'm on version {AppInfo.Version} now, mate.");
            return;
        }
        ShowWhatsNewAfterUpdate(); // also after an update by hand (a new .exe over the old one)
        if (!Online.IsOn) return;
        try
        {
            if (await ProgramUpdate.CheckAsync() is { } r && ProgramUpdate.IsNewer(r))
            {
                _newRelease = r;
                UpdateButton.Content = $"Update to {r.Version}";
                Log.Info("update", $"Version {r.Version} is ready");
                Nigel.Say($"A new Lag Ranger's ready: version {r.Version}. Click the gear when you want it, mate.");
            }
        }
        catch (UpdateException) { /* quiet: the user can check by hand */ }
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        if (_updating) return;
        try
        {
            var r = _newRelease ?? await ProgramUpdate.CheckAsync();
            if (r is null || !ProgramUpdate.IsNewer(r))
            {
                LagDialog.Info(this, "No update", $"You have the newest version ({AppInfo.Version}).");
                return;
            }
            _newRelease = r;
            var choice = LagDialog.Show(this, "Update Lag Ranger?",
                $"Version {r.Version} is ready (you have {AppInfo.Version}). Lag Ranger downloads it from GitHub, checks it, " +
                "replaces this program and starts the new version. This window then closes by itself. Your settings and past checks stay.",
                new[] { "Update Now", "Not Now" });
            if (choice != DialogChoice.First) return;
            // Family rule: a change that Lag Ranger cannot undo gets a final warning after the yes.
            var final = LagDialog.Show(this, "This cannot be undone here",
                $"Lag Ranger replaces itself with version {r.Version}. It cannot go back to version {AppInfo.Version} by itself. " +
                "If you want the old version later, it stays on the GitHub Releases page.",
                new[] { "Update", "Cancel" });
            if (final != DialogChoice.First) return;
            _updating = true;
            UpdateButton.IsEnabled = false;
            Nigel.Say("Downloading the new version. Back in a jiffy, mate.");
            await ProgramUpdate.InstallAsync(r, null);
            Application.Current.Shutdown();
        }
        catch (UpdateException ex)
        {
            Log.Warn("update", "Update not done: " + ex.Message);
            if (_newRelease?.PageUrl is null)
            {
                LagDialog.Info(this, "Update not done", ex.Message + "\n\nNothing was changed.");
                return;
            }
            var choice = LagDialog.Show(this, "Update not done", ex.Message + "\n\nNothing was changed.", new[] { "Open the Download Page", "Close" });
            if (choice == DialogChoice.First) ProgramUpdate.OpenReleasesPage(_newRelease);
        }
        finally
        {
            _updating = false;
            UpdateButton.IsEnabled = true;
        }
    }

    private void UpdateMenuTexts()
    {
        ThemeButton.Content = Theme.ChoiceText;
        CostumeButton.Content = Settings.Current.HolidayCostumes ? "Holiday Costumes: On" : "Holiday Costumes: Off";
    }

    private void Theme_Click(object sender, RoutedEventArgs e) => Theme.Next();

    private void Costume_Click(object sender, RoutedEventArgs e) => HolidayCostume.SetEnabled(!Settings.Current.HolidayCostumes);

    private async void Bug_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        await ReportDialog.ShowAsync(this, bug: true);
    }

    private async void Idea_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        await ReportDialog.ShowAsync(this, bug: false);
    }

    private void Logs_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        try
        {
            Directory.CreateDirectory(AppData.LogFolder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppData.LogFolder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            LagDialog.Info(this, "Logs", "The logs folder could not be opened. It is here:\n" + AppData.LogFolder);
        }
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        var bust = new PixelSprite { Frame = "bust", Scale = 3, HorizontalAlignment = HorizontalAlignment.Left };
        LagDialog.Show(this, "About Lag Ranger",
            $"Version {AppInfo.Version}\n\n" +
            "Lag Ranger finds out why your internet lags. It checks ping, packet loss, Wi-Fi or cable, and which programs use your internet.\n\n" +
            "Fonts: Lilita One, Nunito and Jersey 10 (SIL Open Font License 1.1).\n" +
            "Part of the Pixel Posse family.",
            new[] { "OK" }, bust);
    }
}

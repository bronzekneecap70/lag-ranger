using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LagRanger.App.Controls;
using LagRanger.App.Services;
using LagRanger.App.Network;
using LagRanger.Core;

namespace LagRanger.App;

/// <summary>
/// Layout check for test builds (family rule): "LagRanger.exe --screenshots &lt;folder&gt;" shows every page at
/// three window sizes (normal window, full screen wide, full screen tall) in dark and light, saves a PNG of each,
/// adds Nigel in every holiday costume, and closes. The pages show a fixed sample result, so the pictures can be
/// compared from build to build. Nothing is sent and no settings are saved.
/// </summary>
public partial class MainWindow
{
    public static string? ScreenshotFolder { get; set; }

    private static readonly (string Name, int Width, int Height)[] ShotSizes =
    {
        ("1-window", 1280, 800),
        ("2-wide", 1920, 1040),
        ("3-tall", 1080, 1880),
    };

    private Task TakeScreenshotsAsync(string folder)
    {
        PastChecks.Use(SamplePast());
        return TakeScreenshotsAsync(folder, SampleResult(), new LinkInfo(LinkKind.WiFi, "Wi-Fi adapter", 866, 52, null),
            SampleApps(), (23.4, 1.8), holidays: true);
    }

    /// <summary>Six sample past checks: a good week, then the Wi-Fi trouble of the sample result.</summary>
    private static IReadOnlyList<PastCheck> SamplePast()
    {
        var now = DateTime.Now;
        PastCheck P(int daysAgo, int hour, double ping, double loss, double down, Level level) =>
            new(now.Date.AddDays(-daysAgo).AddHours(hour).AddMinutes(12), ping, loss, down, down / 8, level, false, LinkKind.WiFi);
        return new[]
        {
            P(0, now.Hour > 0 ? now.Hour - 1 : 0, 31, 10, 18.2, Level.Bad),
            P(1, 21, 26, 0, 210, Level.Good),
            P(2, 20, 24, 0, 230, Level.Good),
            P(3, 19, 27, 0.5, 190, Level.Good),
            P(5, 22, 25, 0, 220, Level.Good),
            P(6, 18, 29, 0, 205, Level.Good),
        };
    }

    /// <summary>Every page at the three sizes in both themes, with the given data. Closes the program at the end.</summary>
    private async Task TakeScreenshotsAsync(string folder, CheckResult sample, LinkInfo wifi, IReadOnlyList<AppUse> apps,
        (double Down, double Up) totals, bool holidays)
    {
        Directory.CreateDirectory(folder);
        AppsPage_NoAdmin();
        SpeechBubble.Animate = false;
        AppsPage.StopUpdates();

        // Windows does not let a window grow bigger than the build machine's screen. So the page moves into a
        // Canvas (no size limit) and gets the test size itself.
        var root = RootGrid;
        Content = null;
        var canvas = new Canvas();
        canvas.Children.Add(root);
        Content = canvas;

        var pages = new (string Name, Action Show)[]
        {
            ("1-start", () => { RunTab.IsChecked = true; RunPage.ShowStartCard(); Nigel.Say(NigelLines.Catchphrases[0]); }),
            ("2-chase", () => { RunTab.IsChecked = true; RunPage.ShowChaseStill("Measuring your download speed...", 0.55); }),
            ("3-result", () => { RunTab.IsChecked = true; RunPage.ShowResult(sample, wifi); }),
            ("2b-watch", () => { WatchTab.IsChecked = true; WatchPage.ShowLog(SampleWatch(), true, DateTime.Now.AddMinutes(-47)); }),
            ("4-apps", () => { AppsTab.IsChecked = true; AppsPage.Show(apps); AppsPage.ShowTotals(totals.Down, totals.Up); AppsPage.StopUpdates(); if (holidays) AppsPage.ShowReport(MeasureReport.From(SampleMeasures(), AppMeter.Seconds), DateTime.Now); }),
            ("4b-servers", () => { ServersTab.IsChecked = true; ServersPage.ShowResults(SampleServers(), online: true); }),
            ("5-connection", () => { LinkTab.IsChecked = true; LinkPage.Show(wifi); }),
            ("5b-fix", () => { FixTab.IsChecked = true; FixPage.Open(0); }),
        };

        foreach (var theme in new[] { ThemeChoice.Dark, ThemeChoice.Light })
        {
            Theme.Set(theme);
            foreach (var (size, w, h) in ShotSizes)
            {
                root.Width = w;
                root.Height = h;
                Root_SizeChanged(root, w, h);
                foreach (var (page, show) in pages)
                {
                    show();
                    await Task.Delay(900);
                    Save(Path.Combine(folder, $"{size}-{ThemeName(theme)}-{page}.png"));
                }
                RunTab.IsChecked = true;
                RunPage.ShowStartCard();
                SettingsMenu.IsOpen = true;
                await Task.Delay(700);
                Save(Path.Combine(folder, $"{size}-{ThemeName(theme)}-6-menu.png"));
                SettingsMenu.IsOpen = false;
            }
            // The What's New pop-up (family rule 24), with the lines of two versions
            await SaveDialogAsync(WhatsNewDialog(WhatsNew.Since("1.0.0", AppInfo.Version)),
                Path.Combine(folder, $"8-whats-new-{ThemeName(theme)}.png"));
        }

        if (!holidays)
        {
            Application.Current.Shutdown(0);
            return;
        }

        // Every holiday costume, normal window, dark
        Theme.Set(ThemeChoice.Dark);
        root.Width = 1280;
        root.Height = 800;
        Root_SizeChanged(root, 1280, 800);
        RunPage.ShowStartCard();
        foreach (var holiday in Holidays.All)
        {
            HolidayCostume.Force(holiday);
            Nigel.Say(NigelLines.ForHoliday(holiday)[0]);
            await Task.Delay(500);
            Save(Path.Combine(folder, $"7-holiday-{Holidays.Key(holiday)}.png"));
        }
        Application.Current.Shutdown(0);
    }

    private static void AppsPage_NoAdmin() => Views.AppsView.NoAdmin = true;

    private static string ThemeName(ThemeChoice theme) => theme.ToString().ToLowerInvariant();

    private void Root_SizeChanged(FrameworkElement root, int w, int h)
    {
        root.Measure(new Size(w, h));
        root.Arrange(new Rect(0, 0, w, h));
        SetTall(h > w);
        Nigel.FitTo(h);
        root.UpdateLayout();
        UpdateNigel();
    }

    private static CheckResult SampleResult()
    {
        var router = PingStats.From(new double?[] { 3, 2, 41, 2, null, 3, 2, 38, 2, 3, 2, 2, 55, 3, 2, 2, 3, 2, 2, 3 });
        var internet = PingStats.From(Enumerable.Range(0, 20).Select(i => i is 4 or 11 ? (double?)null : 24 + (i % 5) * 3).ToList());
        return new CheckResult(router, internet, 18.2, 4.1, LinkKind.WiFi, LoadLagMs: 142);
    }

    /// <summary>47 minutes of Lag Watch with a few spikes: two inside the home (Wi-Fi), one past the router.</summary>
    private static LagWatchLog SampleWatch()
    {
        var log = new LagWatchLog(internet: true);
        var start = DateTime.Now.AddMinutes(-47);
        var random = new Random(7);
        for (var i = 0; i < 47 * 60; i++)
        {
            double? router = 2 + random.NextDouble() * 2, net = 22 + random.NextDouble() * 8;
            if (i is >= 610 and < 616) { router = i % 2 == 0 ? null : 180; net = i % 2 == 0 ? null : 260; }
            if (i is >= 1500 and < 1503) net = 190 + i % 3 * 40;
            if (i is >= 2290 and < 2298) { router = 90; net = 320 + (i % 4) * 25; }
            log.Add(new WatchSample(start.AddSeconds(i), router, net));
        }
        return log;
    }

    private static IReadOnlyList<RegionResult> SampleServers()
    {
        var ms = new Dictionary<string, double?>
        {
            ["us-east-1"] = 18, ["us-east-2"] = 14, ["us-west-1"] = 71, ["us-west-2"] = 68, ["ca-central-1"] = 29,
            ["sa-east-1"] = 132, ["eu-west-1"] = 79, ["eu-west-2"] = 84, ["eu-west-3"] = 88, ["eu-central-1"] = 95,
            ["eu-north-1"] = 112, ["ap-south-1"] = 214, ["ap-southeast-1"] = 228, ["ap-northeast-1"] = 152,
            ["ap-northeast-2"] = 171, ["ap-southeast-2"] = 199,
        };
        return GameServers.All.Select(r => new RegionResult(r, ms.GetValueOrDefault(r.Id))).ToList();
    }

    private static IReadOnlyList<AppMeasure> SampleMeasures() => new[]
    {
        new AppMeasure("Cloud backup", 40_000, 1_860_000), new AppMeasure("Web browser", 290_000, 20_000),
        new AppMeasure("Voice chat", 9_000, 8_000), new AppMeasure("Windows Update", 120, 60),
    };

    private static IReadOnlyList<AppUse> SampleApps() => new[]
    {
        new AppUse("Cloud backup", 14, 1_900_000), new AppUse("Web browser", 11, 310_000), new AppUse("Game launcher", 6, null),
        new AppUse("Voice chat", 3, null), new AppUse("Game", 2, null), new AppUse("Music player", 2, null),
        new AppUse("Windows Update", 1, null),
    };

    /// <summary>The page on the window background, with the gear menu drawn on top when it is open (a popup is its own window).</summary>
    private void Save(string path)
    {
        UpdateLayout();
        var element = RootGrid;
        var size = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        var page = Render(element, size.Width, size.Height);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Background, null, size);
            dc.DrawImage(page, size);
            if (SettingsMenu.IsOpen && SettingsMenu.Child is FrameworkElement menu && menu.ActualWidth > 0)
            {
                var at = GearButton.TranslatePoint(new Point(0, GearButton.ActualHeight + SettingsMenu.VerticalOffset), element);
                dc.DrawImage(Render(menu, menu.ActualWidth, menu.ActualHeight), new Rect(at, new Size(menu.ActualWidth, menu.ActualHeight)));
            }
        }
        var bitmap = Render(visual, size.Width, size.Height);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>Shows a dialog without waiting for a click, saves a picture of it, and closes it.</summary>
    private static async Task SaveDialogAsync(LagDialog dialog, string path)
    {
        dialog.ShowActivated = false;
        dialog.Show();
        await Task.Delay(700);
        dialog.UpdateLayout();
        if (dialog.Content is FrameworkElement content && content.ActualWidth > 0)
        {
            var size = new Rect(0, 0, content.ActualWidth, content.ActualHeight);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(dialog.Background, null, size);
                dc.DrawImage(Render(content, size.Width, size.Height), size);
            }
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(Render(visual, size.Width, size.Height)));
            using var file = File.Create(path);
            encoder.Save(file);
        }
        dialog.Close();
    }

    private static RenderTargetBitmap Render(Visual visual, double width, double height)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
}

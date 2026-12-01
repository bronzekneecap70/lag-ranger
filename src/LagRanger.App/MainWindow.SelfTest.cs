using System.IO;
using System.Text;
using System.Windows;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App;

/// <summary>
/// Test run on a real PC (family rule 17): "LagRanger.exe --self-test &lt;folder&gt;". It needs no admin rights,
/// asks no questions and stays OFFLINE: it pings only the PC's own router. It runs one real check with the jeep
/// chase, reads the programs that use the internet and the Wi-Fi or cable link, saves pictures of every page
/// with this real data, writes self-test.txt (cleaned like the log) and closes. Nothing is sent.
/// </summary>
public partial class MainWindow
{
    public static string? SelfTestFolder { get; set; }

    private async Task RunSelfTestAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        Views.AppsView.NoAdmin = true; // family rule 17: a test run never asks for admin
        var text = new StringBuilder();
        void Line(string s) { text.AppendLine(s); Log.Info("self-test", s); }
        Line($"Lag Ranger {AppInfo.Version} self-test, {DateTime.Now:yyyy-MM-dd HH:mm:ss}, {AppInfo.Windows}");
        var area = SystemParameters.WorkArea;
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
        Line($"Primary display work area: {area.Width:0} x {area.Height:0} (scale {dpi.DpiScaleX * 100:0} %), window {ActualWidth:0} x {ActualHeight:0}");
        Line($"Theme: {(Theme.IsLight ? "light" : "dark")} (same as Windows), holiday costume: {HolidayCostume.Current}");

        try
        {
            // 1. The real window: a real check (offline, router only) with the live jeep chase.
            var done = new TaskCompletionSource<CheckResult>();
            RunPage.ResultReady += r => done.TrySetResult(r);
            RunTab.IsChecked = true;
            RunPage.StartCheck();
            await Task.Delay(2500);
            Save(Path.Combine(folder, "0-live-chase.png"));
            var finished = await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(60)));
            if (finished != done.Task)
            {
                Line("FAILED: the check did not end within 60 seconds.");
                RunPage.StopCheck();
                await Task.Delay(1000);
            }
            await Task.Delay(1500);
            Save(Path.Combine(folder, "0-live-result.png"));

            var result = RunPage.LastResult;
            var link = LinkReader.Read();
            Line($"Link: {link.Info.KindText}, link speed {(link.Info.LinkMbps is { } mbps ? $"{mbps:0} Mbps" : "unknown")}, " +
                 $"Wi-Fi signal {(link.Info.SignalPercent is { } sig ? $"{sig} %" : "not shown")}, router {(link.Router is null ? "NOT found" : "found")}");
            if (result?.Router is { } router)
                Line($"Router ping: {router.Received}/{router.Sent} answers, average {router.AverageMs:0.0} ms, " +
                     $"jitter {router.JitterMs:0.0} ms, loss {router.LossPercent:0.#} %");
            else
                Line("Router ping: no result");
            if (result is not null) Line($"Result headline: {result.Headline}");

            // 2. Programs that use the internet, and the PC's total traffic over 2 seconds.
            var apps = AppConnections.Read();
            Line($"Programs with internet connections: {apps.Count}; top: {string.Join(", ", AppTraffic.Top(apps, 5).Select(a => $"{a.Name} ({a.Connections})"))}");
            var totals = await MeasureTotalsAsync(link);
            Line(totals is { } t ? $"PC total now: {t.Down:0.0} Mbps down, {t.Up:0.0} Mbps up" : "PC total: the counters could not be read");

            AppsTab.IsChecked = true;
            AppsPage.Refresh();
            await Task.Delay(2500);
            Save(Path.Combine(folder, "0-live-apps.png"));
            LinkTab.IsChecked = true;
            LinkPage.Refresh();
            await Task.Delay(1200);
            Save(Path.Combine(folder, "0-live-connection.png"));

            Line("Pictures: 0-live-* = this window; the others = the three sizes in both themes, with the data above.");
            Line("Result: OK");
            await File.WriteAllTextAsync(Path.Combine(folder, "self-test.txt"), Log.Clean(text.ToString()));

            // 3. The three window sizes in both themes, with this PC's real data.
            await TakeScreenshotsAsync(folder,
                result ?? new CheckResult(null, PingStats.From(Array.Empty<double?>()), null, null, link.Info.Kind, HomeOnly: true),
                link.Info, apps, totals ?? (0, 0), holidays: false);
        }
        catch (Exception ex)
        {
            Log.Error("self-test", ex);
            Line($"FAILED: {ex.GetType().Name}: {ex.Message}");
            await File.WriteAllTextAsync(Path.Combine(folder, "self-test.txt"), Log.Clean(text.ToString()));
            Application.Current.Shutdown(3);
        }
    }

    private static async Task<(double Down, double Up)?> MeasureTotalsAsync(ActiveLink link)
    {
        var first = AppConnections.Counters(link.Adapter);
        await Task.Delay(2000);
        var second = AppConnections.Counters(link.Adapter);
        if (first is not { } a || second is not { } b) return null;
        return ((b.Received - a.Received) * 8 / 2.0 / 1_000_000, (b.Sent - a.Sent) * 8 / 2.0 / 1_000_000);
    }
}

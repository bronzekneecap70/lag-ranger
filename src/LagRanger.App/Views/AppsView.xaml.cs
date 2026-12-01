using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>
/// What Uses My Internet (owner pick 2A): a short list of the programs with the most internet connections now,
/// "More info" for all of them, and the total download and upload speed of the PC. Read only, local only.
/// </summary>
public partial class AppsView : UserControl
{
    public const int TopCount = 5;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private (long Received, long Sent)? _last;
    private DateTime _lastTime;
    private ActiveLink? _link;
    private bool _showAll;
    private IReadOnlyList<AppMeasure>? _measures;
    private DateTime _measuredAt;
    private bool _measuring;

    /// <summary>Measured speeds stay on the list this long, then the list shows connections only again.</summary>
    private static readonly TimeSpan MeasureKeep = TimeSpan.FromMinutes(5);

    /// <summary>Nigel's line for the corner bubble.</summary>
    public event Action<string>? Say;

    /// <summary>Screenshot and self-test runs: never ask for admin.</summary>
    public static bool NoAdmin { get; set; }

    public AppsView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.WhatUsesMyInternet);
        LineText.Text = Pages.Line(PageId.WhatUsesMyInternet);
        TitleInfo.ToolTip = "Lag Ranger reads the list of open internet connections from Windows. It does not look at what the programs send.";
        NowInfo.ToolTip = "Everything this PC downloads and uploads at the moment, all programs together. Updates every 2 seconds.";
        ListInfo.ToolTip = "Programs sorted by their number of open internet connections. Many connections often mean a download, " +
                           "an update or a cloud backup. If a game lags, close the programs at the top first.";
        MeasureInfo.ToolTip = "Windows tells the speed of each program only to programs with admin rights. Lag Ranger starts a " +
                              "small helper with admin rights for 10 seconds. It counts only how much each program sends and " +
                              "receives. It reads no data, changes nothing, and closes. Lag Ranger itself never runs with admin.";
        _timer.Tick += (_, _) => Refresh();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) { Refresh(); _timer.Start(); }
            else _timer.Stop();
        };
    }

    public void Refresh()
    {
        try
        {
            _link ??= LinkReader.Read();
            UpdateTotals();
            Show(AppConnections.Read());
        }
        catch (Exception ex)
        {
            Log.Error("apps", ex);
        }
    }

    private void UpdateTotals()
    {
        var now = AppConnections.Counters(_link?.Adapter);
        var time = DateTime.UtcNow;
        if (now is { } n && _last is { } l && time > _lastTime)
        {
            var seconds = (time - _lastTime).TotalSeconds;
            DownText.Text = Rating.Format(Metric.Download, Math.Max(0, (n.Received - l.Received) * 8 / 1_000_000.0 / seconds));
            UpText.Text = Rating.Format(Metric.Upload, Math.Max(0, (n.Sent - l.Sent) * 8 / 1_000_000.0 / seconds));
        }
        else if (now is null)
        {
            DownText.Text = UpText.Text = "Not known";
        }
        _last = now;
        _lastTime = time;
    }

    /// <summary>Shows the list (also used by the screenshot run).</summary>
    public void Show(IReadOnlyList<AppUse> apps)
    {
        if (_measures is not null && DateTime.Now - _measuredAt > MeasureKeep)
        {
            _measures = null;
            MeasureNote.Text = "The last measure is more than 5 minutes old. Measure again to see the speed of each program.";
        }
        if (_measures is not null) apps = AppTraffic.WithMeasures(apps, _measures);
        var all = AppTraffic.Top(apps, int.MaxValue);
        Rows.Children.Clear();
        MoreRows.Children.Clear();
        EmptyText.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        for (var i = 0; i < all.Count; i++)
        {
            var app = all[i];
            var count = app.Connections == 1 ? "1 connection" : $"{app.Connections} connections";
            var tag = AppTraffic.IsHogging(app, all)
                ? Ui.Tag("HOGGING", Level.Bad, "This program uses more than half of your internet right now. Pause it while you play.")
                : null;
            var speed = app.Mbps is { } mbps ? Rating.Format(Metric.Download, mbps) : null;
            var value = speed is null ? count : app.Connections == 0 ? speed : $"{speed}, {count}";
            (i < TopCount ? Rows : MoreRows).Children.Add(Ui.Row(app.Name, null, value, tag));
        }
        var more = all.Count - TopCount;
        MoreButton.Visibility = more > 0 ? Visibility.Visible : Visibility.Collapsed;
        MoreRows.Visibility = _showAll ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({all.Count})";
    }

    /// <summary>Screenshot run: fixed totals.</summary>
    public void ShowTotals(double downMbps, double upMbps)
    {
        DownText.Text = Rating.Format(Metric.Download, downMbps);
        UpText.Text = Rating.Format(Metric.Upload, upMbps);
    }

    public void StopUpdates() => _timer.Stop();

    private void Measure_Click(object sender, RoutedEventArgs e) => MeasureWithAdmin();

    /// <summary>
    /// Owner pick 1B: explain first, then start the helper with admin rights (Windows asks). Lag Ranger itself
    /// keeps running without admin. The helper writes one small file in Lag Ranger's folder; it is deleted after reading.
    /// </summary>
    public async void MeasureWithAdmin()
    {
        if (_measuring || NoAdmin) return;
        var owner = Window.GetWindow(this);
        var choice = LagDialog.Show(owner, "Measure each app?",
            $"Windows tells the speed of each program only to programs with admin rights.\n\n" +
            $"Lag Ranger starts a small helper with admin rights for {AppMeter.Seconds} seconds. It counts only how much each " +
            "program downloads and uploads. It reads no data and changes nothing. Then it closes.\n\n" +
            "Windows asks you for permission next.",
            new[] { "Measure With Admin", "Cancel" });
        if (choice != DialogChoice.First) return;

        var file = Path.Combine(AppData.Folder, $"measure-{Guid.NewGuid():N}.json");
        _measuring = true;
        MeasureButton.IsEnabled = false;
        MeasureNote.Text = $"Measuring for {AppMeter.Seconds} seconds...";
        try
        {
            Directory.CreateDirectory(AppData.Folder);
            var exe = Environment.ProcessPath ?? throw new InvalidOperationException("The program path is not known.");
            using var helper = Process.Start(new ProcessStartInfo(exe, $"--measure-apps {AppMeter.Seconds} \"{file}\"")
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (helper is null) throw new InvalidOperationException("The helper did not start.");
            Log.Info("measure", "Helper started with admin rights");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(AppMeter.Seconds + 30));
            await helper.WaitForExitAsync(timeout.Token);
            var result = AppMeter.ReadResult(file);
            if (helper.ExitCode != 0 || result is null)
            {
                Log.Warn("measure", $"Helper ended with code {helper.ExitCode}");
                MeasureNote.Text = "Windows did not let Lag Ranger measure. Try again, or see the log (gear > Open Logs Folder).";
                return;
            }
            _measures = result;
            _measuredAt = DateTime.Now;
            ShowMeasuredNote(_measuredAt);
            Refresh();
            var top = AppTraffic.Top(AppTraffic.WithMeasures(Array.Empty<AppUse>(), result), 1).FirstOrDefault();
            Say?.Invoke(top is { Mbps: >= AppTraffic.HogMinMbps }
                ? NigelLines.ForHog(top.Name)
                : "Measured the lot, mate. Nothing's hogging your internet.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Log.Info("measure", "The user said no to admin rights");
            MeasureNote.Text = "Not measured: Windows did not get permission. That is fine; the list still works.";
        }
        catch (OperationCanceledException)
        {
            Log.Warn("measure", "The helper took too long");
            MeasureNote.Text = "The measure took too long. Try again.";
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            Log.Error("measure", ex);
            MeasureNote.Text = "Lag Ranger could not measure. See the log (gear > Open Logs Folder).";
        }
        finally
        {
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            _measuring = false;
            MeasureButton.IsEnabled = true;
        }
    }

    /// <summary>The line next to the button after a measure (also used by the screenshot run).</summary>
    public void ShowMeasuredNote(DateTime when)
    {
        MeasureButton.Content = "Measure Again";
        MeasureNote.Text = $"Speeds measured at {when:HH:mm} for {AppMeter.Seconds} seconds.";
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        _showAll = !_showAll;
        MoreRows.Visibility = _showAll ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({Rows.Children.Count + MoreRows.Children.Count})";
    }
}

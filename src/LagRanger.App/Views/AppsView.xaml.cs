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
    private DateTime _linkReadAt;
    private bool _showAll;
    private bool _measuring;

    /// <summary>The list order is kept for this long, so rows do not jump around while the user reads them.</summary>
    private static readonly TimeSpan SortEvery = TimeSpan.FromSeconds(10);
    private List<string> _order = new();
    private DateTime _sortedAt;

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
        ReportInfo.ToolTip = "How fast each program downloaded and uploaded during the measure, busiest first. Share = its part " +
                             "of all the traffic of this PC. A program with more than half (and at least 2 Mbps) gets HOGGING.";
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
            // Read the adapter again now and then: Wi-Fi can connect late, or the user changes to a cable.
            if (_link?.Adapter is null || DateTime.UtcNow - _linkReadAt > TimeSpan.FromSeconds(10))
            {
                var old = _link?.Adapter?.Id;
                _link = LinkReader.Read();
                _linkReadAt = DateTime.UtcNow;
                if (_link.Adapter?.Id != old) _last = null; // a new adapter: start counting again
            }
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

    /// <summary>
    /// Shows the list (also used by the screenshot run). The order changes at most every 10 seconds; in between,
    /// the numbers update in place, new programs join at the end, and closed programs leave.
    /// </summary>
    public void Show(IReadOnlyList<AppUse> apps)
    {
        var all = AppTraffic.Top(apps, int.MaxValue);
        var now = DateTime.UtcNow;
        if (now - _sortedAt >= SortEvery || _order.Count == 0)
        {
            _order = all.Select(a => a.Name).ToList();
            _sortedAt = now;
        }
        else
        {
            var names = new HashSet<string>(all.Select(a => a.Name), StringComparer.OrdinalIgnoreCase);
            _order.RemoveAll(n => !names.Contains(n));
            _order.AddRange(all.Select(a => a.Name).Where(n => !_order.Contains(n, StringComparer.OrdinalIgnoreCase)));
            var rank = _order.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i, StringComparer.OrdinalIgnoreCase);
            all = all.OrderBy(a => rank[a.Name]).ToList();
        }
        Rows.Children.Clear();
        MoreRows.Children.Clear();
        EmptyText.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        for (var i = 0; i < all.Count; i++)
        {
            var app = all[i];
            var count = app.Connections == 1 ? "1 connection" : $"{app.Connections} connections";
            (i < TopCount ? Rows : MoreRows).Children.Add(Ui.Row(app.Name, null, count, null));
        }
        var more = all.Count - TopCount;
        MoreButton.Visibility = more > 0 ? Visibility.Visible : Visibility.Collapsed;
        MoreRows.Visibility = _showAll ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({all.Count})";
    }

    /// <summary>The plain report after a measure (also used by the screenshot run).</summary>
    public void ShowReport(MeasureReport report, DateTime when)
    {
        ReportCard.Visibility = Visibility.Visible;
        ReportHeadline.Text = report.Headline;
        ReportLine.Text = report.Line(when);
        MeasureButton.Content = "Measure Again";
        MeasureNote.Text = "The report is below.";

        var t = ReportTable;
        t.Children.Clear();
        t.RowDefinitions.Clear();
        t.ColumnDefinitions.Clear();
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 120 });
        foreach (var _ in Enumerable.Range(0, 3)) t.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        void Cell(int row, int column, UIElement element)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            t.Children.Add(element);
        }
        TextBlock Text(string text, bool head = false, bool right = false)
        {
            var block = new TextBlock
            {
                Text = text, FontSize = head ? 13 : 15, FontWeight = head ? FontWeights.Bold : FontWeights.Normal,
                Margin = new Thickness(0, 0, 18, 8), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = right ? TextAlignment.Right : TextAlignment.Left,
            };
            if (head) block.SetResourceReference(TextBlock.ForegroundProperty, "SoftBrush");
            return block;
        }

        t.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Cell(0, 0, Text("Program", true));
        Cell(0, 1, Text("Download", true, true));
        Cell(0, 2, Text("Upload", true, true));
        Cell(0, 3, Text("Share", true, true));
        if (report.Rows.Count == 0)
        {
            t.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var none = Text("Nothing measured.");
            Grid.SetColumnSpan(none, 4);
            Cell(1, 0, none);
            return;
        }
        for (var i = 0; i < report.Rows.Count; i++)
        {
            var r = report.Rows[i];
            t.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Cell(i + 1, 0, Text(r.Name));
            Cell(i + 1, 1, Text(ReportRow.Speed(r.DownMbps), right: true));
            Cell(i + 1, 2, Text(ReportRow.Speed(r.UpMbps), right: true));
            Cell(i + 1, 3, Text(r.SharePercent < 1 ? "Under 1 %" : $"{r.SharePercent:0} %", right: true));
            if (r.Hogging)
            {
                var tag = Ui.Tag("HOGGING", Level.Bad, "This program used more than half of your internet. Pause it while you play or call.");
                tag.Margin = new Thickness(0, 0, 0, 8);
                tag.VerticalAlignment = VerticalAlignment.Center;
                Cell(i + 1, 4, tag);
            }
        }
    }

    private void CloseReport_Click(object sender, RoutedEventArgs e)
    {
        ReportCard.Visibility = Visibility.Collapsed;
        MeasureNote.Text = "See the speed of each program. Needs admin for 10 seconds.";
    }

    /// <summary>While the helper runs: the admin banner with a countdown (also used by the screenshot run).</summary>
    public void ShowAdminBanner(bool on, double fraction = 0)
    {
        AdminBanner.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        MeasureRow.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        AdminProgress.Value = fraction;
        var left = Math.Max(0, (int)Math.Ceiling(AppMeter.Seconds * (1 - fraction)));
        AdminText.Text = $"A small helper with admin rights is measuring each program. It only counts traffic and closes by itself " +
                         $"in {left} {(left == 1 ? "second" : "seconds")}. Lag Ranger itself runs without admin.";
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
        var banner = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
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
            var started = DateTime.UtcNow;
            ShowAdminBanner(true);
            banner.Tick += (_, _) => ShowAdminBanner(true, Math.Min(1, (DateTime.UtcNow - started).TotalSeconds / AppMeter.Seconds));
            banner.Start();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(AppMeter.Seconds + 30));
            await helper.WaitForExitAsync(timeout.Token);
            var result = AppMeter.ReadResult(file);
            if (helper.ExitCode != 0 || result is null)
            {
                Log.Warn("measure", $"Helper ended with code {helper.ExitCode}");
                MeasureNote.Text = "Windows did not let Lag Ranger measure. Try again, or see the log (gear > Open Logs Folder).";
                return;
            }
            var report = MeasureReport.From(result, AppMeter.Seconds);
            ShowAdminBanner(false);
            ShowReport(report, DateTime.Now);
            Say?.Invoke(report.Rows.FirstOrDefault() is { Hogging: true } top
                ? NigelLines.ForHog(top.Name)
                : "Report's ready, mate. Have a squiz below.");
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
            banner.Stop();
            ShowAdminBanner(false);
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            _measuring = false;
            MeasureButton.IsEnabled = true;
        }
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        _showAll = !_showAll;
        MoreRows.Visibility = _showAll ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({Rows.Children.Count + MoreRows.Children.Count})";
    }
}

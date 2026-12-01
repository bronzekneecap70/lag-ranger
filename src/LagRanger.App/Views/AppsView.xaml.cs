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

    public AppsView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.WhatUsesMyInternet);
        LineText.Text = Pages.Line(PageId.WhatUsesMyInternet);
        TitleInfo.ToolTip = "Lag Ranger reads the list of open internet connections from Windows. It does not look at what the programs send.";
        NowInfo.ToolTip = "Everything this PC downloads and uploads at the moment, all programs together. Updates every 2 seconds.";
        ListInfo.ToolTip = "Programs sorted by their number of open internet connections. Many connections often mean a download, " +
                           "an update or a cloud backup. If a game lags, close the programs at the top first.";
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
            var value = app.Mbps is { } mbps ? $"{Rating.Format(Metric.Download, mbps)}, {count}" : count;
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

    private void More_Click(object sender, RoutedEventArgs e)
    {
        _showAll = !_showAll;
        MoreRows.Visibility = _showAll ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({Rows.Children.Count + MoreRows.Children.Count})";
    }
}

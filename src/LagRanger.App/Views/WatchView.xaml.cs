using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>
/// Lag Watch: pings once a second until the user stops it, draws the graph and lists the lag spikes with the time,
/// how long, how bad and where they started. It keeps running while the user is on another tab.
/// </summary>
public partial class WatchView : UserControl
{
    private const int SpikeTop = 8;
    private readonly LagWatcher _watcher = new();
    private bool _showAll;
    private int _spikesSaid;
    private DateTime _lastSay;

    /// <summary>Nigel's line for the corner bubble.</summary>
    public event Action<string>? Say;

    /// <summary>Asks the user to go online (the main window shows the question).</summary>
    public Func<bool>? AskToGoOnline { get; set; }

    public bool Running => _watcher.Running;

    public WatchView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.LagWatch);
        LineText.Text = Pages.Line(PageId.LagWatch);
        TitleInfo.ToolTip = "Lag that comes and goes is easy to miss with one check. Lag Watch pings your router and (online) " +
                            "Cloudflare's 1.1.1.1 once a second, as long as you want, even while you play. It notes every lag spike: " +
                            "when, how long, how bad, and if it started inside your home or past your router. Nothing is saved.";
        GraphInfo.ToolTip = "One dot per second, the newest on the right. On a long watch, a dot shows the highest ping of a few seconds, " +
                            "so short spikes stay visible. Red dots: lag spikes. Red bars at the top: pings that never came back. " +
                            "Dashed line: the spike line (your usual ping + 50 ms, at least 80 ms).";
        SpikeInfo.ToolTip = "A lag spike is one or more seconds in a row with a ping above the spike line, or lost pings. " +
                            "Inside your home: your router was slow or silent at the same time (often Wi-Fi). " +
                            "Past your router: your router was fine, so the delay was at your provider or further away.";
        _watcher.Sampled += Update;
        _watcher.RunningChanged += _ => Update();
        Online.Changed += OnlineChanged;
        Update();
    }

    /// <summary>Going offline stops a watch that pings the internet: offline, Lag Ranger talks only to the router.</summary>
    private void OnlineChanged()
    {
        if (!Online.IsOn && _watcher.Running && _watcher.Log is { Internet: true })
        {
            _watcher.Stop();
            Say?.Invoke("You went offline, so I've stopped the watch, mate. Start it again to watch your router.");
        }
        Update();
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_watcher.Running)
        {
            _watcher.Stop();
            Say?.Invoke("Watch over, mate. Have a gander at the spikes below.");
            return;
        }
        _showAll = false;
        _spikesSaid = 0;
        if (!_watcher.Start(Online.IsOn))
        {
            LagDialog.Info(Window.GetWindow(this), "No router found",
                "Offline, Lag Watch pings only your router, and Lag Ranger did not find one. Check the cable or the Wi-Fi " +
                "connection, or go online to watch the ping to the internet.");
            return;
        }
        Say?.Invoke("Binoculars up! I'll keep an eye on your ping, mate.");
    }

    /// <summary>Closing the program stops the watch.</summary>
    public void StopWatching() => _watcher.Stop();

    private void GoOnline_Click(object sender, RoutedEventArgs e) => AskToGoOnline?.Invoke();

    private void More_Click(object sender, RoutedEventArgs e)
    {
        _showAll = !_showAll;
        Update();
    }

    private void Update()
    {
        ShowLog(_watcher.Log, _watcher.Running, _watcher.Started);
    }

    /// <summary>Shows a watch (also used by the screenshot run with sample data).</summary>
    public void ShowLog(LagWatchLog? log, bool running, DateTime started)
    {
        StartButton.Content = running ? "Stop Watching" : log is null ? "Start Watching" : "Start a New Watch";
        StartButton.ToolTip = running ? "Stop the watch. The graph and the spikes stay until you start a new watch."
            : log is null ? "Start pinging once a second. You can use other tabs or play while Lag Ranger watches."
            : "Start again. The graph and the list of the last watch are cleared.";
        OfflineNote.Visibility = Online.IsOn || running ? Visibility.Collapsed : Visibility.Visible;
        if (log is null)
        {
            StatusText.Text = "Not watching.";
            SummaryText.Text = "Tip: start it before you play, and look here when the game lags.";
            Graph.Show(null);
            SpikeCard.Visibility = Visibility.Collapsed;
            return;
        }
        var what = log.Internet ? "your router and the internet" : "your router";
        StatusText.Text = running
            ? $"Watching {what} since {started:HH:mm} ({LagWatchLog.Length(log.Duration)})."
            : $"Stopped after {LagWatchLog.Length(log.Duration)}.";
        SummaryText.Text = log.Summary;
        GraphTitle.Text = log.Internet ? "Ping to the Internet, Every Second" : "Ping to Your Router, Every Second";
        Graph.Show(log);

        var spikes = log.Spikes;
        SpikeCard.Visibility = spikes.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        AdviceText.Text = log.Advice ?? "";
        AdviceText.Visibility = log.Advice is null ? Visibility.Collapsed : Visibility.Visible;
        ShowSpikes(spikes);

        if (running && spikes.Count > _spikesSaid && DateTime.Now - _lastSay > TimeSpan.FromMinutes(1))
        {
            _lastSay = DateTime.Now;
            Say?.Invoke("Crikey, a lag spike! I've jotted it down, mate.");
        }
        _spikesSaid = spikes.Count;
    }

    private void ShowSpikes(IReadOnlyList<LagSpike> spikes)
    {
        var t = SpikeTable;
        t.Children.Clear();
        t.RowDefinitions.Clear();
        t.ColumnDefinitions.Clear();
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 90 });
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 90 });
        t.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        void Cell(int row, int column, UIElement element)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            t.Children.Add(element);
        }
        TextBlock Text(string text, bool head = false)
        {
            var block = new TextBlock
            {
                Text = text, FontSize = head ? 13 : 15, FontWeight = head ? FontWeights.Bold : FontWeights.Normal,
                Margin = new Thickness(0, 0, 18, 8), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            };
            if (head) block.SetResourceReference(TextBlock.ForegroundProperty, "SoftBrush");
            return block;
        }

        t.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Cell(0, 0, Text("Time", true));
        Cell(0, 1, Text("How long", true));
        Cell(0, 2, Text("How bad", true));
        Cell(0, 3, Text("Where it started", true));
        var list = spikes.Reverse().ToList(); // newest first
        var shown = _showAll ? list : list.Take(SpikeTop).ToList();
        for (var i = 0; i < shown.Count; i++)
        {
            var s = shown[i];
            t.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Cell(i + 1, 0, Text(s.Start.ToString("HH:mm:ss")));
            Cell(i + 1, 1, Text(LagWatchLog.Length(s.Length)));
            Cell(i + 1, 2, Text(s.What));
            Cell(i + 1, 3, Text(s.PlaceText));
            var tag = Ui.Tag(Rating.Tag(s.Level), s.Level, s.Level == Level.Bad
                ? "Bad: a long spike, several lost pings or a ping of 300 ms or more. You feel this in games and calls."
                : "Okay: a short spike. You may notice a small hitch in a fast game.");
            tag.Margin = new Thickness(0, 0, 0, 8);
            tag.VerticalAlignment = VerticalAlignment.Center;
            Cell(i + 1, 4, tag);
        }
        MoreButton.Visibility = list.Count > SpikeTop ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = _showAll ? "Show fewer" : $"Show all ({list.Count})";
    }
}

using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>
/// Run Check (owner pick 1A): one big button, then a short result with ping, packet loss and speed. While the
/// check runs, Nigel flees the kangaroos in his jeep. Details sit behind "More info" and the (i) marks.
/// </summary>
public partial class RunCheckView : UserControl
{
    private CancellationTokenSource? _cancel;
    private CheckResult? _pending;
    private string? _lastChaseLine;
    private readonly Random _random = new();

    /// <summary>Nigel's line for the corner bubble.</summary>
    public event Action<string>? Say;

    /// <summary>True while the jeep chase runs (Nigel leaves his corner to drive the jeep).</summary>
    public event Action<bool>? Driving;

    /// <summary>Asks the user to go online (the main window shows the question). Returns true when online.</summary>
    public Func<bool>? AskToGoOnline { get; set; }

    public CheckResult? LastResult { get; private set; }

    public bool IsDriving => ChaseCard.Visibility == Visibility.Visible;

    public event Action<CheckResult>? ResultReady;

    public RunCheckView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.RunCheck);
        LineText.Text = Pages.Line(PageId.RunCheck);
        TitleInfo.ToolTip = "Lag Ranger pings your router and two big internet servers, then measures your speed. " +
                            "If something is wrong, it tells you if the problem is in your home or past your router.";
        SpeedInfo.ToolTip = $"Downloads and uploads test data from Cloudflare's speed test server for about 14 seconds " +
                            $"(at most {(SpeedTest.MaxDownloadBytes + SpeedTest.MaxUploadBytes) / 1_000_000} MB). " +
                            "Switch it off on a metered connection.";
        SpeedBox.IsChecked = Settings.Current.SpeedTest;
        PastInfo.ToolTip = "Your last 20 checks, so you can see if the lag is new or always there. " +
                           "Only the time and the numbers are saved, on this PC only.";
        PastChecks.Changed += ShowPast;
        ShowPast();
        Chase.Finished += ShowPendingResult;
        Online.Changed += UpdateOnline;
        UpdateOnline();
    }

    private void UpdateOnline()
    {
        OfflineNote.Visibility = Online.IsOn ? Visibility.Collapsed : Visibility.Visible;
        SpeedBox.IsEnabled = Online.IsOn;
        SpeedBox.ToolTip = Online.IsOn ? null : "The speed test needs the internet. Go online first.";
    }

    private void Speed_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        Settings.Current.SpeedTest = SpeedBox.IsChecked == true;
        Settings.Save();
    }

    private void GoOnline_Click(object sender, RoutedEventArgs e) => AskToGoOnline?.Invoke();

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        if (_cancel is not null) return;
        _cancel = new CancellationTokenSource();
        var online = Online.IsOn;
        ShowRunning();
        try
        {
            var progress = new Progress<CheckProgress>(p =>
            {
                StepText.Text = p.Step;
                Progress.Value = p.Fraction;
            });
            _pending = await CheckRunner.RunAsync(online, online && SpeedBox.IsChecked == true, progress, _cancel.Token);
            Chase.Finish(); // the result shows when the kangaroos have hopped away
        }
        catch (OperationCanceledException)
        {
            Log.Info("check", "Stopped by the user");
            Chase.Stop();
            Driving?.Invoke(false);
            ShowStart();
            Say?.Invoke("No worries, mate. Check stopped.");
        }
        catch (Exception ex)
        {
            Log.Error("check", ex);
            Chase.Stop();
            Driving?.Invoke(false);
            ShowStart();
            Say?.Invoke("Strewth, something went wrong. Give it another go, mate.");
        }
        finally
        {
            _cancel?.Dispose();
            _cancel = null;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _cancel?.Cancel();

    /// <summary>Self-test run: starts a check as if the user clicked Run Check.</summary>
    public void StartCheck() => Run_Click(this, new RoutedEventArgs());

    /// <summary>Self-test run: stops a check as if the user clicked Stop.</summary>
    public void StopCheck() => _cancel?.Cancel();

    private void ShowRunning()
    {
        StartCard.Visibility = Visibility.Collapsed;
        ResultCard.Visibility = Visibility.Collapsed;
        ChaseCard.Visibility = Visibility.Visible;
        StepText.Text = "Getting ready...";
        Progress.Value = 0;
        Driving?.Invoke(true);
        PastCard.Visibility = Visibility.Collapsed;
        Chase.Start();
        ChaseBubble.Say(_lastChaseLine = NigelLines.ForChase(_random, _lastChaseLine));
    }

    private void ShowStart()
    {
        ChaseCard.Visibility = Visibility.Collapsed;
        ShowPast();
        ResultCard.Visibility = LastResult is null ? Visibility.Collapsed : Visibility.Visible;
        StartCard.Visibility = LastResult is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowPendingResult()
    {
        if (_pending is null) return;
        PastChecks.Add(_pending);
        ShowResult(_pending, LinkReader.Read().Info);
        _pending = null;
    }

    /// <summary>Shows a result (also used by the screenshot run with a sample result).</summary>
    public void ShowResult(CheckResult result, LinkInfo link)
    {
        LastResult = result;
        ChaseCard.Visibility = Visibility.Collapsed;
        StartCard.Visibility = Visibility.Collapsed;
        ResultCard.Visibility = Visibility.Visible;
        Driving?.Invoke(false); // after the cards change, so the corner Nigel sees the chase has ended
        ShowPast();

        HeadlineText.Text = result.Headline;
        PlaceText.Text = result.PlaceText ?? "";
        PlaceText.Visibility = result.PlaceText is null ? Visibility.Collapsed : Visibility.Visible;

        Lines.Children.Clear();
        foreach (var line in result.MainLines) Lines.Children.Add(Ui.ResultRow(line));

        MoreLines.Children.Clear();
        foreach (var line in result.MoreLines) MoreLines.Children.Add(Ui.ResultRow(line));
        if (result.Router is { } router && !result.HomeOnly)
        {
            var routerText = router.NoAnswer ? "No answer" : $"{Math.Round(router.AverageMs):0} ms, {Rating.Format(Metric.PacketLoss, router.LossPercent)} lost";
            MoreLines.Children.Add(Ui.Row("Your router", "The ping to your own router. It shows if the problem is inside your home (Wi-Fi, cables) or past it.",
                routerText, null));
        }
        MoreLines.Visibility = Visibility.Collapsed;
        MoreButton.Content = "More info";
        MoreButton.Visibility = MoreLines.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        var tip = link.Tip(result);
        TipText.Text = tip ?? "";
        TipText.Visibility = tip is null ? Visibility.Collapsed : Visibility.Visible;

        Say?.Invoke(NigelLines.ForResult(result));
        ResultReady?.Invoke(result);
    }

    /// <summary>Screenshot run: the chase card with a still frame.</summary>
    public void ShowChaseStill(string step, double fraction)
    {
        StartCard.Visibility = Visibility.Collapsed;
        ResultCard.Visibility = Visibility.Collapsed;
        ChaseCard.Visibility = Visibility.Visible;
        PastCard.Visibility = Visibility.Collapsed;
        StepText.Text = step;
        Progress.Value = fraction;
        Chase.ShowStill(10);
        ChaseBubble.Say(NigelLines.Chase[0]);
        Driving?.Invoke(true);
    }

    public void ShowStartCard()
    {
        LastResult = null;
        ShowStart();
    }

    private const int PastTop = 5;
    private bool _showAllPast;

    private void ShowPast()
    {
        var list = PastChecks.List;
        PastCard.Visibility = list.Count == 0 || IsDriving ? Visibility.Collapsed : Visibility.Visible;
        var trend = CheckHistory.Trend(list);
        TrendText.Text = trend ?? "";
        TrendText.Visibility = trend is null ? Visibility.Collapsed : Visibility.Visible;
        PastRows.Children.Clear();
        PastMoreRows.Children.Clear();
        var now = DateTime.Now;
        for (var i = 0; i < list.Count; i++)
        {
            var check = list[i];
            var tag = Ui.Tag(Rating.Tag(check.Overall), check.Overall, Rating.TagHelp(check.Overall));
            var name = check.When(now) + (check.HomeOnly ? " (home network)" : "");
            (i < PastTop ? PastRows : PastMoreRows).Children.Add(Ui.Row(name, null, check.Summary, tag, square: false));
        }
        PastMoreButton.Visibility = list.Count > PastTop ? Visibility.Visible : Visibility.Collapsed;
        PastMoreRows.Visibility = _showAllPast ? Visibility.Visible : Visibility.Collapsed;
        PastMoreButton.Content = _showAllPast ? "Show fewer" : $"Show all ({list.Count})";
    }

    private void PastMore_Click(object sender, RoutedEventArgs e)
    {
        _showAllPast = !_showAllPast;
        ShowPast();
    }

    private void ClearPast_Click(object sender, RoutedEventArgs e)
    {
        var choice = LagDialog.Show(Window.GetWindow(this), "Clear past checks?",
            "Lag Ranger removes the list of your past checks from this PC. You cannot undo this.", new[] { "Clear", "Cancel" });
        if (choice != DialogChoice.First) return;
        PastChecks.Clear();
        LagDialog.Info(Window.GetWindow(this), "Past checks cleared", "The list of past checks is now empty.");
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        var show = MoreLines.Visibility != Visibility.Visible;
        MoreLines.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = show ? "Less info" : "More info";
    }
}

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

    /// <summary>A fix button was clicked (the main window opens the page).</summary>
    public event Action<FixAction>? FixRequested;

    public RunCheckView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.RunCheck);
        LineText.Text = Pages.Line(PageId.RunCheck);
        TitleInfo.ToolTip = "Lag Ranger pings your router and two big internet servers, then measures your speed. " +
                            "If something is wrong, it tells you if the problem is in your home or past your router.";
        PingInfo.ToolTip = "Pings your router and two big internet servers for about 5 seconds. Shows ping, packet loss and jitter, " +
                           "and where a problem starts: inside your home or past your router. Uses almost no data.";
        DownInfo.ToolTip = $"Downloads test data from Cloudflare's speed test server over {SpeedTest.DownloadStreams} connections at once " +
                           $"for {SpeedTest.DownloadTime.TotalSeconds:0} seconds, like the big speed test sites. A fast line uses a lot of data " +
                           "(about 1 GB at 1000 Mbps). Untick it on a metered connection.";
        UpInfo.ToolTip = $"Uploads test data (zeros) to Cloudflare's speed test server for {SpeedTest.UploadTime.TotalSeconds:0} seconds. " +
                         "Nothing about you is sent. Untick it on a metered connection.";
        PingBox.IsChecked = Settings.Current.PingTest;
        DownBox.IsChecked = Settings.Current.DownloadTest;
        UpBox.IsChecked = Settings.Current.UploadTest;
        FixInfo.ToolTip = "The most likely causes of what Lag Ranger found, most likely first, and what you can do. " +
                          "Lag Ranger changes nothing itself. A button only opens a page.";
        PastInfo.ToolTip = "Your last 20 checks, so you can see if the lag is new or always there. " +
                           "Only the time and the numbers are saved, on this PC only.";
        PastChecks.Changed += ShowPast;
        ShowPast();
        Chase.Finished += ShowPendingResult;
        Online.Changed += UpdateOnline;
        UpdateOnline();
    }

    /// <summary>Back online: the user's own ping choice comes back.</summary>
    private void RestorePingChoice()
    {
        if (Online.IsOn) PingBox.IsChecked = Settings.Current.PingTest;
    }

    private void UpdateOnline()
    {
        OfflineNote.Visibility = Online.IsOn ? Visibility.Collapsed : Visibility.Visible;
        RestorePingChoice();
        foreach (var box in new[] { DownBox, UpBox })
        {
            box.IsEnabled = Online.IsOn;
            box.ToolTip = Online.IsOn ? null : "The speed tests need the internet. Go online first.";
        }
        // Offline, the ping to the router is the only test, so it always runs.
        PingBox.IsEnabled = Online.IsOn;
        if (!Online.IsOn && PingBox.IsChecked != true) { PingBox.IsChecked = true; }
        PingBox.ToolTip = Online.IsOn ? null : "Offline, Lag Ranger always pings your router.";
        UpdateParts();
    }

    /// <summary>The tests that run now. Offline, only the ping to the router can run.</summary>
    private CheckParts Parts => Online.IsOn
        ? new CheckParts(PingBox.IsChecked == true, DownBox.IsChecked == true, UpBox.IsChecked == true)
        : new CheckParts(true, false, false);

    private void UpdateParts()
    {
        var parts = Parts;
        RunButton.IsEnabled = parts.Any;
        var seconds = (parts.Ping ? 5 : 0) + (parts.Download ? SpeedTest.DownloadTime.TotalSeconds : 0) + (parts.Upload ? SpeedTest.UploadTime.TotalSeconds : 0);
        TimeText.Text = parts.Any ? $"Takes about {seconds + 2:0} seconds." : "Tick at least one test.";
    }

    private void Parts_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (Online.IsOn) Settings.Current.PingTest = PingBox.IsChecked == true;
        Settings.Current.DownloadTest = DownBox.IsChecked == true;
        Settings.Current.UploadTest = UpBox.IsChecked == true;
        Settings.Save();
        UpdateParts();
    }

    private void GoOnline_Click(object sender, RoutedEventArgs e) => AskToGoOnline?.Invoke();

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        if (_cancel is not null || !Parts.Any) return;
        _cancel = new CancellationTokenSource();
        ErrorText.Visibility = Visibility.Collapsed;
        var online = Online.IsOn;
        ShowRunning();
        try
        {
            var progress = new Progress<CheckProgress>(p =>
            {
                StepText.Text = p.Step;
                Progress.Value = p.Fraction;
            });
            _pending = await CheckRunner.RunAsync(online, Parts, progress, _cancel.Token);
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
            ErrorText.Text = "The check did not finish because of an error. Try again. If it happens again, use Report a Bug in the gear menu.";
            ErrorText.Visibility = Visibility.Visible;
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
        StartCard.Visibility = Visibility.Visible; // the tests stay tickable after a check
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
        StartCard.Visibility = Visibility.Visible;
        ResultCard.Visibility = Visibility.Visible;
        RunButton.Content = "Run Again";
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

        var fixes = Advice.For(result, link);
        ShowFixes(fixes);
        var tip = fixes.Count > 0 ? null : link.Tip(result); // the fixes already say it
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

    private bool _showAllFixes;

    private void ShowFixes(IReadOnlyList<Fix> fixes)
    {
        _showAllFixes = false;
        FixBox.Visibility = fixes.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        FixRows.Children.Clear();
        FixMoreRows.Children.Clear();
        for (var i = 0; i < fixes.Count; i++)
            (i == 0 ? FixRows : FixMoreRows).Children.Add(FixRow(i + 1, fixes[i]));
        FixMoreRows.Visibility = Visibility.Collapsed;
        FixMoreButton.Visibility = fixes.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        FixMoreButton.Content = $"Show all causes ({fixes.Count})";
    }

    /// <summary>One cause: number, cause, why (soft), what to do, and a button when a page can help.</summary>
    private Grid FixRow(int number, Fix fix)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
        badge.SetResourceReference(Border.BackgroundProperty, "SkyBrush");
        var digit = new TextBlock { Text = number.ToString(), FontWeight = FontWeights.Bold, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        digit.SetResourceReference(TextBlock.ForegroundProperty, "OnSkyBrush");
        badge.Child = digit;
        grid.Children.Add(badge);

        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = fix.Cause, FontSize = 16, FontWeight = FontWeights.SemiBold });
        var why = new TextBlock { Text = fix.Why, FontSize = 14, Margin = new Thickness(0, 2, 0, 0) };
        why.SetResourceReference(TextBlock.ForegroundProperty, "SoftBrush");
        body.Children.Add(why);
        var todo = new TextBlock { FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
        todo.Inlines.Add(new System.Windows.Documents.Run("Fix: ") { FontWeight = FontWeights.Bold });
        todo.Inlines.Add(new System.Windows.Documents.Run(fix.Todo));
        body.Children.Add(todo);
        if (fix.ActionText is { } text)
        {
            var button = new Button { Content = text, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            button.SetResourceReference(StyleProperty, "LimeButton");
            button.Click += (_, _) => FixRequested?.Invoke(fix.Action);
            var wrap = new WrapPanel();
            wrap.Children.Add(button);
            body.Children.Add(wrap);
        }
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);
        return grid;
    }

    private void FixMore_Click(object sender, RoutedEventArgs e)
    {
        _showAllFixes = !_showAllFixes;
        FixMoreRows.Visibility = _showAllFixes ? Visibility.Visible : Visibility.Collapsed;
        FixMoreButton.Content = _showAllFixes ? "Show fewer" : $"Show all causes ({FixRows.Children.Count + FixMoreRows.Children.Count})";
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
        var owner = Window.GetWindow(this);
        var choice = LagDialog.Show(owner, "Clear past checks?",
            $"Lag Ranger removes the list of your {PastChecks.List.Count} past checks from this PC.", new[] { "Clear", "Cancel" });
        if (choice != DialogChoice.First) return;
        var old = PastChecks.Clear();
        var after = LagDialog.Show(owner, "Past checks cleared",
            "The list of past checks is now empty. Click Undo to get it back.", new[] { "OK", "Undo" }, cancelIndex: 0);
        if (after == DialogChoice.Second) PastChecks.Restore(old);
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        var show = MoreLines.Visibility != Visibility.Visible;
        MoreLines.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.Content = show ? "Less info" : "More info";
    }
}

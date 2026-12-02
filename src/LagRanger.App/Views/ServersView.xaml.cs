using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>
/// Game Server Ping: the lag to the cloud regions where many online games run their servers, grouped by part of
/// the world, with the best region on top. Online only.
/// </summary>
public partial class ServersView : UserControl
{
    private bool _running;

    public event Action<string>? Say;

    public Func<bool>? AskToGoOnline { get; set; }

    public ServersView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.GameServers);
        LineText.Text = Pages.Line(PageId.GameServers);
        TitleInfo.ToolTip = "Many online games run their servers in the big cloud data centers of Amazon Web Services. Lag Ranger " +
                            "times a normal secure connection to each region's public address (4 tries, the fastest counts), " +
                            "because many game servers do not answer pings. It sends nothing about you. Your game's own number " +
                            "can be a little different, but the order of the regions is the same.";
        Online.Changed += UpdateOnline;
        UpdateOnline();
        HeadlineText.Text = "";
        HintText.Text = "In games that let you pick a server region, pick the one with the lowest number.";
    }

    private void UpdateOnline()
    {
        OfflineNote.Visibility = Online.IsOn ? Visibility.Collapsed : Visibility.Visible;
        RunButton.IsEnabled = Online.IsOn && !_running;
    }

    private void GoOnline_Click(object sender, RoutedEventArgs e) => AskToGoOnline?.Invoke();

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        if (_running || !Online.IsOn) return;
        _running = true;
        UpdateOnline();
        Progress.Value = 0;
        Progress.Visibility = Visibility.Visible;
        HeadlineText.Text = "Pinging the server regions...";
        try
        {
            var results = await ServerPinger.RunAsync(GameServers.All, new Progress<double>(f => Progress.Value = f), CancellationToken.None);
            ShowResults(results);
            Say?.Invoke(GameServers.Best(results) is { } best
                ? $"{best.Region.Name}'s your closest mob, mate. Pick that one in your game."
                : "No servers answering, mate. Check your connection.");
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or InvalidOperationException)
        {
            Log.Error("servers", ex);
            HeadlineText.Text = "The servers could not be measured. Check your internet connection and try again.";
        }
        finally
        {
            _running = false;
            Progress.Visibility = Visibility.Collapsed;
            RunButton.Content = "Ping Again";
            UpdateOnline();
        }
    }

    /// <summary>Shows the results (also used by the screenshot run).</summary>
    public void ShowResults(IReadOnlyList<RegionResult> results, bool online = false)
    {
        if (online) // screenshot run: show the page as it looks online (nothing is sent)
        {
            OfflineNote.Visibility = Visibility.Collapsed;
            RunButton.IsEnabled = true;
        }
        HeadlineText.Text = GameServers.Headline(results);
        RunButton.Content = "Ping Again";
        Areas.Children.Clear();
        var best = GameServers.Best(results);
        foreach (var area in GameServers.Areas)
        {
            var rows = results.Where(r => r.Region.Area == area).OrderBy(r => r.Ms ?? double.MaxValue).ToList();
            if (rows.Count == 0) continue;
            var card = new Border { Margin = new Thickness(0, 16, 0, 0) };
            card.SetResourceReference(StyleProperty, "Card");
            var panel = new StackPanel();
            var title = new TextBlock { Text = area, Margin = new Thickness(0, 0, 0, 12) };
            title.SetResourceReference(StyleProperty, "CardTitle");
            panel.Children.Add(title);
            foreach (var r in rows)
            {
                var value = r.Ms is { } ms ? $"{ms:0} ms" : "No answer";
                var name = r == best ? r.Region.Name + "  (best)" : r.Region.Name;
                var tag = r.Level is { } level ? Ui.Tag(Rating.Tag(level), level, level switch
                {
                    Level.Good => "Good: fine for fast games (40 ms or less).",
                    Level.Fair => "Okay: playable, but you may notice it in fast shooters (41 to 80 ms).",
                    _ => "Bad: you feel the lag in most online games (more than 80 ms).",
                }) : null;
                panel.Children.Add(Ui.Row(name, null, value, tag));
            }
            card.Child = panel;
            Areas.Children.Add(card);
        }
    }
}

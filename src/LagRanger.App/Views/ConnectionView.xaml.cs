using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using LagRanger.App.Network;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Views;

/// <summary>Wi-Fi or Cable: how the PC connects to the router, the Wi-Fi signal, and one tip. Read only.</summary>
public partial class ConnectionView : UserControl
{
    public Func<CheckResult?>? LastResult { get; set; }

    public ConnectionView()
    {
        InitializeComponent();
        TitleText.Text = Pages.Title(PageId.MyConnection);
        LineText.Text = Pages.Line(PageId.MyConnection);
        TitleInfo.ToolTip = "A cable gives the steadiest ping. Wi-Fi is easy, but walls, distance and other devices can make it drop data.";
        IsVisibleChanged += (_, _) => { if (IsVisible) Refresh(); };
    }

    public void Refresh()
    {
        try { Show(LinkReader.Read().Info); }
        catch (Exception ex) { Log.Error("link", ex); }
    }

    /// <summary>Shows a connection (also used by the screenshot run).</summary>
    public void Show(LinkInfo link)
    {
        KindText.Text = link.KindText;
        KindIcon.Text = link.Kind switch
        {
            LinkKind.WiFi => "",   // Wi-Fi
            LinkKind.Cable => "",  // Ethernet
            LinkKind.None => "",   // network off
            _ => "",               // network
        };
        Rows.Children.Clear();
        if (link.Kind == LinkKind.WiFi)
        {
            Rows.Children.Add(link.SignalPercent is { } signal
                ? Ui.Row("Signal", "How strong the Wi-Fi signal is where your PC stands. Under 45 % often causes lag spikes.",
                    $"{signal} %", Ui.Tag(Rating.Tag(link.SignalLevel!.Value), link.SignalLevel.Value, Rating.TagHelp(link.SignalLevel.Value)))
                : Ui.Row("Signal", "Newer Windows versions share the Wi-Fi signal only with apps that may use the location. " +
                                   "Lag Ranger does not change this setting. You can see the signal in the Windows network settings.",
                    "Windows did not share it", null));
        }
        if (link.LinkMbps is { } mbps)
            Rows.Children.Add(Ui.Row("Speed to your router", "The speed between your PC and your router, not your internet speed. " +
                                                             "Run Check measures the internet speed.", $"{mbps:0} Mbps", null));
        if (link.Kind != LinkKind.None)
            Rows.Children.Add(Ui.Row("Adapter", null, link.AdapterName, null));

        var tip = link.Kind == LinkKind.None ? "Your PC is not connected. Check the cable or join a Wi-Fi network." : link.Tip(LastResult?.Invoke());
        TipText.Text = tip ?? "";
        TipText.Visibility = tip is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:network-status") { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { Log.Warn("link", ex.Message); }
    }
}

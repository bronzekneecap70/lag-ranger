using System.Net;
using System.Net.NetworkInformation;
using System.Windows.Threading;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>
/// Lag Watch: pings the router and (online) Cloudflare's 1.1.1.1 once a second until the user clicks Stop.
/// Runs in the background, so the user can use other tabs or play. Nothing is saved.
/// </summary>
public sealed class LagWatcher
{
    private CancellationTokenSource? _stop;

    public LagWatchLog? Log { get; private set; }

    public bool Running => _stop is not null;

    public DateTime Started { get; private set; }

    /// <summary>A new second was added (on the UI thread).</summary>
    public event Action? Sampled;

    public event Action<bool>? RunningChanged;

    /// <summary>Starts the watch. False when there is nothing to ping: offline and no router found.</summary>
    public bool Start(bool online)
    {
        if (Running) return true;
        var link = LinkReader.Read();
        if (!online && link.Router is null)
        {
            Services.Log.Info("watch", "Not started: offline and no router found");
            return false;
        }
        Log = new LagWatchLog(online);
        Started = DateTime.Now;
        _stop = new CancellationTokenSource();
        var token = _stop.Token;
        var dispatcher = Dispatcher.CurrentDispatcher;
        Services.Log.Info("watch", $"Start: {(online ? "online" : "home network only")}, router {(link.Router is null ? "not found" : "found")}");
        RunningChanged?.Invoke(true);
        _ = Task.Run(() => LoopAsync(link.Router, online ? Pinger.InternetServers[0] : null, dispatcher, token));
        return true;
    }

    public void Stop()
    {
        if (_stop is null) return;
        _stop.Cancel();
        _stop.Dispose();
        _stop = null;
        Services.Log.Info("watch", $"Stop after {LagWatchLog.Length(Log?.Duration ?? TimeSpan.Zero)}, {Log?.Spikes.Count ?? 0} spikes");
        RunningChanged?.Invoke(false);
    }

    private async Task LoopAsync(IPAddress? router, IPAddress? internet, Dispatcher dispatcher, CancellationToken token)
    {
        using var routerPing = new Ping();
        using var internetPing = new Ping();
        var next = DateTime.UtcNow;
        try
        {
            while (!token.IsCancellationRequested)
            {
                var time = DateTime.Now;
                var r = router is null ? Task.FromResult<double?>(null) : Pinger.OneAsync(routerPing, router);
                var i = internet is null ? Task.FromResult<double?>(null) : Pinger.OneAsync(internetPing, internet);
                await Task.WhenAll(r, i);
                var sample = new WatchSample(time, await r, await i);
                await dispatcher.InvokeAsync(() =>
                {
                    if (token.IsCancellationRequested) return;
                    Log?.Add(sample);
                    Sampled?.Invoke();
                });
                next += TimeSpan.FromSeconds(1);
                var wait = next - DateTime.UtcNow;
                if (wait < TimeSpan.Zero) next = DateTime.UtcNow; // the PC was asleep or busy: go on from now
                else await Task.Delay(wait, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Services.Log.Error("watch", ex);
            await dispatcher.InvokeAsync(() => { if (!token.IsCancellationRequested) Stop(); }); // only this watch, not a newer one
        }
    }
}

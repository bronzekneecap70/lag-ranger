using System.Net;
using System.Net.NetworkInformation;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>Sends a row of normal pings (ICMP echo). No admin rights needed.</summary>
public static class Pinger
{
    /// <summary>Two large public servers that answer pings: Cloudflare and Google. Used only when online.</summary>
    public static readonly IPAddress[] InternetServers = { IPAddress.Parse("1.1.1.1"), IPAddress.Parse("8.8.8.8") };

    public const int Count = 20;
    private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(250);
    private const int TimeoutMs = 1000;

    /// <summary>Pings each address <see cref="Count"/> times, all addresses side by side. Reports progress 0..1.</summary>
    public static async Task<IReadOnlyDictionary<IPAddress, PingStats>> RunAsync(IReadOnlyList<IPAddress> targets,
        IProgress<double>? progress, CancellationToken cancel, int count = Count)
    {
        var samples = targets.ToDictionary(t => t, _ => new List<double?>());
        var pingers = targets.ToDictionary(t => t, _ => new Ping());
        try
        {
            for (var i = 0; i < count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                var round = targets.Select(async t => samples[t].Add(await OneAsync(pingers[t], t))).ToList();
                await Task.WhenAll(round.Append(Task.Delay(Gap, cancel)));
                progress?.Report((i + 1) / (double)count);
            }
        }
        finally
        {
            foreach (var p in pingers.Values) p.Dispose();
        }
        return samples.ToDictionary(s => s.Key, s => PingStats.From(s.Value));
    }

    internal static async Task<double?> OneAsync(Ping ping, IPAddress target)
    {
        try
        {
            var reply = await ping.SendPingAsync(target, TimeoutMs);
            return reply.Status == IPStatus.Success ? Math.Max(reply.RoundtripTime, 0.5) : null;
        }
        catch (PingException ex)
        {
            Log.Warn("ping", ex.GetBaseException().Message);
            return null;
        }
    }
}

/// <summary>
/// Pings one server every 250 ms in the background, for "lag under load": while the speed test fills the line,
/// the rise of the ping shows how much a busy line delays game data.
/// </summary>
public sealed class LoadPinger : IAsyncDisposable
{
    private readonly List<double> _samples = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    public LoadPinger(IPAddress target)
    {
        _loop = Task.Run(async () =>
        {
            using var ping = new Ping();
            while (!_stop.IsCancellationRequested)
            {
                var ms = await Pinger.OneAsync(ping, target);
                if (ms is { } v) lock (_samples) _samples.Add(v);
                try { await Task.Delay(250, _stop.Token); } catch (OperationCanceledException) { }
            }
        });
    }

    /// <summary>The pings that came back so far.</summary>
    public IReadOnlyList<double> Samples
    {
        get { lock (_samples) return _samples.ToList(); }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        try { await _loop; } catch (Exception ex) when (ex is OperationCanceledException or PingException) { }
        _stop.Dispose();
    }
}

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>
/// Game Server Ping: times a normal TCP connection to each region (port 443). The name is looked up first, so
/// only the connection time counts. 4 tries per region, the fastest counts (like the ping in a game's server list).
/// Only when the user is online.
/// </summary>
public static class ServerPinger
{
    public const int Tries = 4;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public static async Task<IReadOnlyList<RegionResult>> RunAsync(IReadOnlyList<ServerRegion> regions, IProgress<double>? progress, CancellationToken cancel)
    {
        var done = 0;
        using var gate = new SemaphoreSlim(4); // a few at a time, so they do not slow each other down
        var tasks = regions.Select(async region =>
        {
            await gate.WaitAsync(cancel);
            try { return new RegionResult(region, await MeasureAsync(region.Host, cancel)); }
            finally
            {
                gate.Release();
                progress?.Report(Interlocked.Increment(ref done) / (double)regions.Count);
            }
        }).ToList();
        var results = await Task.WhenAll(tasks);
        Log.Info("servers", $"Pinged {results.Length} regions, {results.Count(r => r.Ms is not null)} answered, best " +
                            $"{GameServers.Best(results)?.Region.Id ?? "-"} {GameServers.Best(results)?.Ms?.ToString("0") ?? "-"} ms");
        return results;
    }

    private static async Task<double?> MeasureAsync(string host, CancellationToken cancel)
    {
        IPAddress address;
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, AddressFamily.InterNetwork, cancel);
            if (addresses.Length == 0) return null;
            address = addresses[0];
        }
        catch (SocketException ex)
        {
            Log.Warn("servers", $"{host}: name not found ({ex.SocketErrorCode})");
            return null;
        }

        double? best = null;
        for (var i = 0; i < Tries; i++)
        {
            cancel.ThrowIfCancellationRequested();
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(Timeout);
            var clock = Stopwatch.StartNew();
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, 443), limit.Token);
                var ms = clock.Elapsed.TotalMilliseconds;
                best = best is null ? ms : Math.Min(best.Value, ms);
            }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { /* no answer in time */ }
            catch (SocketException) { /* refused or unreachable */ }
        }
        return best;
    }
}

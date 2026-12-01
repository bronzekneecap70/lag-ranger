using System.Diagnostics;
using System.Net.Http;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>
/// Download and upload speed with Cloudflare's public speed test server (speed.cloudflare.com). Runs only when
/// the user is online and has the speed test switched on. It sends only test data (zeros), nothing about the user.
/// Limits: at most <see cref="MaxDownloadBytes"/> down and <see cref="MaxUploadBytes"/> up, a few seconds each.
/// </summary>
public static class SpeedTest
{
    private const string Server = "https://speed.cloudflare.com";
    public const long MaxDownloadBytes = 100_000_000;
    public const long MaxUploadBytes = 25_000_000;
    private const int Streams = 4;
    private static readonly TimeSpan DownloadTime = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan UploadTime = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan WarmUp = TimeSpan.FromSeconds(1);

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LagRanger/" + AppInfo.Version);
        return client;
    }

    /// <summary>Download speed in Mbps. The first second is not counted (the connection speeds up first).</summary>
    public static async Task<double?> DownloadAsync(IProgress<double>? progress, CancellationToken cancel)
    {
        long total = 0, counted = 0;
        var clock = Stopwatch.StartNew();
        TimeSpan? countFrom = null;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stop.CancelAfter(DownloadTime);

        async Task Stream()
        {
            var buffer = new byte[64 * 1024];
            while (!stop.IsCancellationRequested && Interlocked.Read(ref total) < MaxDownloadBytes)
            {
                using var response = await Http.GetAsync($"{Server}/__down?bytes=25000000", HttpCompletionOption.ResponseHeadersRead, stop.Token);
                response.EnsureSuccessStatusCode();
                await using var body = await response.Content.ReadAsStreamAsync(stop.Token);
                int read;
                while ((read = await body.ReadAsync(buffer, stop.Token)) > 0)
                {
                    Interlocked.Add(ref total, read);
                    if (clock.Elapsed >= WarmUp)
                    {
                        countFrom ??= clock.Elapsed;
                        Interlocked.Add(ref counted, read);
                    }
                    progress?.Report(Math.Min(1, clock.Elapsed / DownloadTime));
                    if (Interlocked.Read(ref total) >= MaxDownloadBytes) return;
                }
            }
        }

        try { await Task.WhenAll(Enumerable.Range(0, Streams).Select(_ => Stream())); }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { /* time is up: normal end */ }
        catch (HttpRequestException ex)
        {
            Log.Warn("speed", "Download test failed: " + ex.Message);
            if (counted == 0) return null;
        }
        cancel.ThrowIfCancellationRequested();
        var time = clock.Elapsed - (countFrom ?? clock.Elapsed);
        Log.Info("speed", $"Download {total / 1_000_000} MB in {clock.Elapsed.TotalSeconds:0.0} s");
        return counted > 0 ? CheckResult.Mbps(counted, time) : null;
    }

    /// <summary>Upload speed in Mbps: test data (zeros) is sent to the speed test server.</summary>
    public static async Task<double?> UploadAsync(IProgress<double>? progress, CancellationToken cancel)
    {
        const int chunk = 2_000_000;
        var data = new byte[chunk];
        long sent = 0;
        var clock = Stopwatch.StartNew();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stop.CancelAfter(UploadTime);

        async Task Stream()
        {
            while (!stop.IsCancellationRequested && Interlocked.Read(ref sent) < MaxUploadBytes)
            {
                using var content = new ByteArrayContent(data);
                using var response = await Http.PostAsync($"{Server}/__up", content, stop.Token);
                response.EnsureSuccessStatusCode();
                Interlocked.Add(ref sent, chunk);
                progress?.Report(Math.Min(1, clock.Elapsed / UploadTime));
            }
        }

        try { await Task.WhenAll(Enumerable.Range(0, Streams).Select(_ => Stream())); }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { }
        catch (HttpRequestException ex)
        {
            Log.Warn("speed", "Upload test failed: " + ex.Message);
            if (sent == 0) return null;
        }
        cancel.ThrowIfCancellationRequested();
        Log.Info("speed", $"Upload {sent / 1_000_000} MB in {clock.Elapsed.TotalSeconds:0.0} s");
        return sent > 0 ? CheckResult.Mbps(sent, clock.Elapsed) : null;
    }
}

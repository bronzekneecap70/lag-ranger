using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>Progress of a speed test: the share of the time used, and the speed so far (null at the start).</summary>
public readonly record struct SpeedProgress(double Fraction, double? Mbps);

/// <summary>
/// Bandwidth test with Cloudflare's public speed test server (speed.cloudflare.com). Runs only when the user is
/// online and has ticked the test. It sends only test data (zeros), nothing about the user.
/// Like the big speed test sites, it uses several connections at the same time for a fixed time, so a fast line
/// gets full. The first seconds are not counted: a connection needs a moment to reach full speed.
/// </summary>
public static class SpeedTest
{
    private const string Server = "https://speed.cloudflare.com";
    // The server refuses requests above about 25 MB (HTTP 403), and many requests in a row (429): see RunStreams.
    public const int DownloadStreams = 8, UploadStreams = 6;
    public static readonly TimeSpan DownloadTime = TimeSpan.FromSeconds(10), UploadTime = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan WarmUp = TimeSpan.FromSeconds(2);

    /// <summary>Safety limits (a 2.5 Gbps line fills them in the test time).</summary>
    public const long MaxDownloadBytes = 3_000_000_000, MaxUploadBytes = 1_500_000_000;

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        // One TCP connection per stream (HTTP/1.1), as the speed test sites do.
        var handler = new SocketsHttpHandler { MaxConnectionsPerServer = 16, AutomaticDecompression = DecompressionMethods.None };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestVersion = HttpVersion.Version11;
        client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact;
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LagRanger/" + AppInfo.Version);
        return client;
    }

    /// <summary>Counts bytes and gives the speed after the warm-up.</summary>
    private sealed class Meter(TimeSpan length)
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private long _total, _counted, _startTicks = -1;
        public long Total => Interlocked.Read(ref _total);
        public TimeSpan Elapsed => _clock.Elapsed;

        public void Add(int bytes)
        {
            Interlocked.Add(ref _total, bytes);
            if (_clock.Elapsed < WarmUp) return;
            Interlocked.CompareExchange(ref _startTicks, _clock.Elapsed.Ticks, -1);
            Interlocked.Add(ref _counted, bytes);
        }

        private double? _frozen;

        /// <summary>
        /// The server stopped a connection (it allows about 1 GB per test): the speed so far is the result, because
        /// after this moment fewer connections run and the number would only fall. A connection that fails before
        /// the warm-up is over freezes nothing: the other connections go on and give the speed.
        /// </summary>
        public void Freeze()
        {
            lock (this)
            {
                if (_frozen is not null || Interlocked.Read(ref _startTicks) < 0 || Interlocked.Read(ref _counted) == 0) return;
                if (Live is { } live && live > 0) _frozen = live;
            }
        }

        public double? Mbps
        {
            get
            {
                lock (this) if (_frozen is { } f) return f;
                return Live;
            }
        }

        private double? Live
        {
            get
            {
                var start = Interlocked.Read(ref _startTicks);
                if (start < 0) return Total > 0 ? CheckResult.Mbps(Total, _clock.Elapsed) : null;
                var time = _clock.Elapsed - TimeSpan.FromTicks(start);
                return time.TotalSeconds < 0.5 ? CheckResult.Mbps(Total, _clock.Elapsed) : CheckResult.Mbps(Interlocked.Read(ref _counted), time);
            }
        }

        public SpeedProgress Progress => new(Math.Min(1, _clock.Elapsed / length), Mbps);
    }

    /// <summary>Download speed in Mbps.</summary>
    public static async Task<double?> DownloadAsync(IProgress<SpeedProgress>? progress, CancellationToken cancel)
    {
        var meter = new Meter(DownloadTime);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stop.CancelAfter(DownloadTime);
        var lastReport = TimeSpan.Zero;

        async Task Stream()
        {
            var buffer = new byte[128 * 1024];
            while (!stop.IsCancellationRequested && meter.Total < MaxDownloadBytes)
            {
                using var response = await Http.GetAsync($"{Server}/__down?bytes=25000000", HttpCompletionOption.ResponseHeadersRead, stop.Token);
                response.EnsureSuccessStatusCode();
                await using var body = await response.Content.ReadAsStreamAsync(stop.Token);
                int read;
                while ((read = await body.ReadAsync(buffer, stop.Token)) > 0)
                {
                    meter.Add(read);
                    if (meter.Elapsed - lastReport > TimeSpan.FromMilliseconds(250))
                    {
                        lastReport = meter.Elapsed;
                        progress?.Report(meter.Progress);
                    }
                    if (meter.Total >= MaxDownloadBytes) return;
                }
            }
        }

        return await RunStreams(DownloadStreams, Stream, meter, "Download", cancel);
    }

    /// <summary>Upload speed in Mbps: test data (zeros) is sent to the speed test server.</summary>
    public static async Task<double?> UploadAsync(IProgress<SpeedProgress>? progress, CancellationToken cancel)
    {
        var meter = new Meter(UploadTime);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stop.CancelAfter(UploadTime);
        var lastReport = TimeSpan.Zero;
        void Sent(int bytes)
        {
            meter.Add(bytes);
            if (meter.Elapsed - lastReport > TimeSpan.FromMilliseconds(250))
            {
                lastReport = meter.Elapsed;
                progress?.Report(meter.Progress);
            }
        }

        async Task Stream()
        {
            while (!stop.IsCancellationRequested && meter.Total < MaxUploadBytes)
            {
                using var content = new ZeroContent(25_000_000, Sent);
                using var response = await Http.PostAsync($"{Server}/__up", content, stop.Token);
                response.EnsureSuccessStatusCode();
            }
        }

        return await RunStreams(UploadStreams, Stream, meter, "Upload", cancel);
    }

    /// <summary>
    /// Runs the streams until the time is up. A stream that fails (for example the server says "too many requests")
    /// stops on its own; the others go on, and the speed comes from the data that arrived.
    /// </summary>
    private static async Task<double?> RunStreams(int count, Func<Task> stream, Meter meter, string what, CancellationToken cancel)
    {
        var failures = 0;
        async Task Guarded()
        {
            try { await stream(); }
            catch (OperationCanceledException) { /* time is up or the user clicked Stop */ }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                meter.Freeze();
                if (Interlocked.Increment(ref failures) == 1) Log.Warn("speed", $"{what}: a connection stopped: {ex.Message}");
            }
        }
        await Task.WhenAll(Enumerable.Range(0, count).Select(_ => Guarded()));
        cancel.ThrowIfCancellationRequested();
        var mbps = meter.Total > 0 ? meter.Mbps : null;
        Log.Info("speed", $"{what} {meter.Total / 1_000_000} MB in {meter.Elapsed.TotalSeconds:0.0} s, {count} connections" +
                          $"{(failures > 0 ? $" ({failures} stopped early)" : "")}: {mbps?.ToString("0") ?? "-"} Mbps");
        return mbps;
    }

    /// <summary>Test data (zeros) that reports each block as it goes out, so the upload speed is live.</summary>
    private sealed class ZeroContent(long length, Action<int> sent) : HttpContent
    {
        private static readonly byte[] Block = new byte[64 * 1024];

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            await SerializeToStreamAsync(stream, context, CancellationToken.None);

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancel)
        {
            var left = length;
            while (left > 0)
            {
                var n = (int)Math.Min(Block.Length, left);
                await stream.WriteAsync(Block.AsMemory(0, n), cancel);
                sent(n);
                left -= n;
            }
        }

        protected override bool TryComputeLength(out long size)
        {
            size = length;
            return true;
        }
    }
}

using System.Net;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>A step of Run Check, for the progress line under the jeep.</summary>
public sealed record CheckProgress(string Step, double Fraction);

/// <summary>
/// Runs one check. Offline: only the user's own router is pinged. Online: the router and two public servers,
/// then (if switched on) the speed test. The best of the two servers counts, so one slow server does not
/// make a good connection look bad.
/// </summary>
public static class CheckRunner
{
    /// <summary>Runs the parts the user ticked. Download and upload run only online.</summary>
    public static async Task<CheckResult> RunAsync(bool online, CheckParts parts, IProgress<CheckProgress> progress, CancellationToken cancel)
    {
        var down = online && parts.Download;
        var up = online && parts.Upload;
        var ping = parts.Ping || (!down && !up); // offline with only speed ticked: the router check still runs
        Log.Info("check", $"Start: {(online ? "online" : "home network only")}, ping {(ping ? "on" : "off")}, " +
                          $"download {(down ? "on" : "off")}, upload {(up ? "on" : "off")}");
        var link = await Task.Run(LinkReader.Read, cancel);

        // Share of the progress bar, by the time each part takes: pings ~5 s, download ~10 s, upload ~8 s.
        double pingTime = ping ? 5 : 0, downTime = down ? SpeedTest.DownloadTime.TotalSeconds : 0, upTime = up ? SpeedTest.UploadTime.TotalSeconds : 0;
        var all = pingTime + downTime + upTime;
        double pingShare = pingTime / all, downShare = downTime / all, upShare = upTime / all;

        PingStats? router = null;
        var internet = PingStats.From(Array.Empty<double?>());
        PingStats? loadIdle = null; // the quiet pings to the server that the load test pings
        if (ping)
        {
            var targets = new List<IPAddress>();
            if (link.Router is not null) targets.Add(link.Router);
            if (online) targets.AddRange(Pinger.InternetServers.Where(a => !targets.Contains(a)));
            var step = online ? "Pinging your router and the internet..." : "Pinging your router...";
            progress.Report(new CheckProgress(step, 0));
            IReadOnlyDictionary<IPAddress, PingStats> pings = new Dictionary<IPAddress, PingStats>();
            if (targets.Count > 0)
                pings = await Pinger.RunAsync(targets, new Progress<double>(f => progress.Report(new CheckProgress(step, f * pingShare))), cancel);
            router = link.Router is not null ? pings[link.Router] : null;
            if (online) loadIdle = pings.GetValueOrDefault(Pinger.InternetServers[0]);
            internet = online
                ? Pinger.InternetServers.Select(s => pings[s]).OrderBy(p => p.LossPercent).ThenBy(p => p.AverageMs).First()
                : router ?? PingStats.From(Array.Empty<double?>());
        }

        double? downMbps = null, upMbps = null, loadLag = null;
        // Speed tests run even when the servers do not answer pings: some networks block pings but not the internet.
        if (online && (down || up))
        {
            // Lag under load: the ping while the line is quiet, then while the speed test fills it.
            var loadTarget = Pinger.InternetServers[0];
            var idle = loadIdle is { NoAnswer: false } quiet ? quiet.AverageMs : await IdlePingAsync(loadTarget, cancel);
            var rises = new List<double>();
            if (down)
            {
                await using var load = new LoadPinger(loadTarget);
                downMbps = await SpeedTest.DownloadAsync(new Progress<SpeedProgress>(p => progress.Report(new CheckProgress(
                    p.Mbps is { } m ? $"Measuring your download speed: {Rating.Format(Metric.Download, m)}" : "Measuring your download speed...",
                    pingShare + p.Fraction * downShare))), cancel);
                if (LoadLag.Rise(idle, load.Samples) is { } r) rises.Add(r);
            }
            if (up)
            {
                await using var load = new LoadPinger(loadTarget);
                upMbps = await SpeedTest.UploadAsync(new Progress<SpeedProgress>(p => progress.Report(new CheckProgress(
                    p.Mbps is { } m ? $"Measuring your upload speed: {Rating.Format(Metric.Upload, m)}" : "Measuring your upload speed...",
                    pingShare + downShare + p.Fraction * upShare))), cancel);
                if (LoadLag.Rise(idle, load.Samples) is { } r) rises.Add(r);
            }
            if (rises.Count > 0) loadLag = rises.Max();
        }
        progress.Report(new CheckProgress("Done.", 1));

        var speedFailed = (down && downMbps is null) || (up && upMbps is null);
        var result = new CheckResult(router, internet, downMbps, upMbps, link.Info.Kind, HomeOnly: !online, PingRun: ping, SpeedFailed: speedFailed, LoadLagMs: loadLag);
        Log.Info("check", $"Done: ping {(ping ? internet.AverageMs.ToString("0") : "-")} ms, loss {(ping ? internet.LossPercent.ToString("0.#") : "-")} %, " +
                          $"jitter {(ping ? internet.JitterMs.ToString("0") : "-")} ms, router loss {router?.LossPercent.ToString("0.#") ?? "-"} %, " +
                          $"down {downMbps?.ToString("0") ?? "-"}, up {upMbps?.ToString("0") ?? "-"}, load +{loadLag?.ToString("0") ?? "-"} ms, place {result.Place}");
        return result;
    }

    /// <summary>The quiet ping before the speed test, when the ping test was not ticked: 8 pings, the average counts.</summary>
    private static async Task<double?> IdlePingAsync(IPAddress target, CancellationToken cancel)
    {
        var stats = await Pinger.RunAsync(new[] { target }, null, cancel, count: 8);
        return stats[target].NoAnswer ? null : stats[target].AverageMs;
    }
}

/// <summary>The tests the user ticked on the Run Check page.</summary>
public sealed record CheckParts(bool Ping, bool Download, bool Upload)
{
    public bool Any => Ping || Download || Upload;
}

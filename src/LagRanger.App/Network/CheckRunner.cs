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
    public static async Task<CheckResult> RunAsync(bool online, bool speedTest, IProgress<CheckProgress> progress, CancellationToken cancel)
    {
        Log.Info("check", $"Start: {(online ? "online" : "home network only")}, speed test {(online && speedTest ? "on" : "off")}");
        var link = await Task.Run(LinkReader.Read, cancel);

        var targets = new List<IPAddress>();
        if (link.Router is not null) targets.Add(link.Router);
        if (online) targets.AddRange(Pinger.InternetServers);

        // Share of the progress bar: pings 30 %, download 45 %, upload 25 % (pings only: 100 %).
        var withSpeed = online && speedTest;
        var pingShare = withSpeed ? 0.30 : 1.0;
        progress.Report(new CheckProgress(online ? "Pinging your router and the internet..." : "Pinging your router...", 0));

        IReadOnlyDictionary<IPAddress, PingStats> pings = new Dictionary<IPAddress, PingStats>();
        if (targets.Count > 0)
            pings = await Pinger.RunAsync(targets, new Progress<double>(f => progress.Report(
                new CheckProgress(online ? "Pinging your router and the internet..." : "Pinging your router...", f * pingShare))), cancel);

        PingStats? router = link.Router is not null ? pings[link.Router] : null;
        var internet = online
            ? Pinger.InternetServers.Select(s => pings[s]).OrderBy(p => p.LossPercent).ThenBy(p => p.AverageMs).First()
            : router ?? PingStats.From(Array.Empty<double?>());

        double? down = null, up = null;
        if (withSpeed && !internet.NoAnswer)
        {
            down = await SpeedTest.DownloadAsync(new Progress<double>(f =>
                progress.Report(new CheckProgress("Measuring your download speed...", 0.30 + f * 0.45))), cancel);
            up = await SpeedTest.UploadAsync(new Progress<double>(f =>
                progress.Report(new CheckProgress("Measuring your upload speed...", 0.75 + f * 0.25))), cancel);
        }
        progress.Report(new CheckProgress("Done.", 1));

        var result = new CheckResult(router, internet, down, up, link.Info.Kind, HomeOnly: !online);
        Log.Info("check", $"Done: ping {internet.AverageMs:0} ms, loss {internet.LossPercent:0.#} %, jitter {internet.JitterMs:0} ms, " +
                          $"router loss {router?.LossPercent.ToString("0.#") ?? "-"} %, down {down?.ToString("0") ?? "-"}, up {up?.ToString("0") ?? "-"}, " +
                          $"place {result.Place}");
        return result;
    }
}

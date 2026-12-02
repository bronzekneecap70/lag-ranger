namespace LagRanger.Core;

/// <summary>
/// One past check, as saved on this PC (history.json in the program's folder). Only numbers and the time:
/// no addresses, no adapter or program names.
/// </summary>
public sealed record PastCheck(DateTime Time, double? PingMs, double? LossPercent, double? DownloadMbps, double? UploadMbps,
    Level Overall, bool HomeOnly, LinkKind Link)
{
    public static PastCheck From(CheckResult result, DateTime time) => new(
        time,
        !result.PingRun || result.Internet.NoAnswer ? null : Math.Round(result.Internet.AverageMs, 1),
        !result.PingRun || result.Internet.Sent == 0 ? null : Math.Round(result.Internet.LossPercent, 1),
        result.DownloadMbps is { } d ? Math.Round(d, 1) : null,
        result.UploadMbps is { } u ? Math.Round(u, 1) : null,
        result.Overall, result.HomeOnly, result.Link);

    /// <summary>"Today 14:05", "Yesterday 09:30" or "Mon 3 Nov, 21:10".</summary>
    public string When(DateTime now)
    {
        var day = (now.Date - Time.Date).Days;
        var clock = Time.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        return day switch
        {
            0 => $"Today {clock}",
            1 => $"Yesterday {clock}",
            _ => Time.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture) + ", " + clock,
        };
    }

    /// <summary>The short summary for the list: "24 ms, 0 % lost, 180 Mbps".</summary>
    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (PingMs is { } p) parts.Add(Rating.Format(Metric.Ping, p));
            else if (LossPercent is not null) parts.Add("No answer"); // pinged, nothing came back
            if (LossPercent is { } l && PingMs is not null) parts.Add($"{Rating.Format(Metric.PacketLoss, l)} lost");
            if (DownloadMbps is { } d) parts.Add($"{Rating.Format(Metric.Download, d)} down");
            if (UploadMbps is { } u) parts.Add($"{Rating.Format(Metric.Upload, u)} up");
            return string.Join(", ", parts);
        }
    }
}

public static class CheckHistory
{
    /// <summary>The list keeps the newest 20 checks.</summary>
    public const int Max = 20;

    /// <summary>The list with the new check first, cut to <see cref="Max"/>.</summary>
    public static IReadOnlyList<PastCheck> Add(IEnumerable<PastCheck> list, PastCheck check) =>
        new[] { check }.Concat(list).OrderByDescending(c => c.Time).Take(Max).ToList();

    /// <summary>
    /// Compares the newest check with the ones before it: null when there are too few, else a short line,
    /// e.g. "Your ping is 35 ms higher than usual." Uses the median, so one bad check does not move "usual".
    /// </summary>
    public static string? Trend(IReadOnlyList<PastCheck> list)
    {
        if (list.Count < 4) return null;
        // A bad result after mostly good ones says more than the ping alone.
        var earlier = list.Skip(1).Select(c => c.Overall).ToList();
        if (list[0].Overall == Level.Bad && earlier.Count(l => l == Level.Good) * 2 > earlier.Count)
            return "This check is worse than usual. Your earlier checks were good, so something changed.";
        if (list[0].PingMs is not { } now) return null;
        var before = list.Skip(1).Where(c => c.PingMs is not null && c.HomeOnly == list[0].HomeOnly).Select(c => c.PingMs!.Value).ToList();
        if (before.Count < 3) return null;
        var usual = Median(before);
        var diff = now - usual;
        if (diff >= Math.Max(15, usual * 0.5)) return $"Your ping is {diff:0} ms higher than usual ({usual:0} ms).";
        if (-diff >= Math.Max(15, usual * 0.5)) return $"Your ping is {-diff:0} ms lower than usual ({usual:0} ms).";
        return $"Your ping is about the same as usual ({usual:0} ms).";
    }

    public static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }
}

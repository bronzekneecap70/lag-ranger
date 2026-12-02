namespace LagRanger.Core;

/// <summary>
/// One program that uses the network now. BytesPerSecond is null when it is not measured (a measure needs a
/// short check with admin rights); Connections is the number of open internet connections of the program.
/// </summary>
public sealed record AppUse(string Name, int Connections, double? BytesPerSecond)
{
    public double? Mbps => BytesPerSecond * 8 / 1_000_000;
}

/// <summary>One program's measured traffic (bytes per second), from the short admin check.</summary>
public sealed record AppMeasure(string Name, double DownBytesPerSecond, double UpBytesPerSecond)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double TotalBytesPerSecond => DownBytesPerSecond + UpBytesPerSecond;
}

public static class AppTraffic
{
    /// <summary>
    /// Adds measured speeds to the list of programs. A program that was measured but has no open connection now
    /// is still listed (it used the internet during the check). Programs below 1 kB/s count as not measured.
    /// </summary>
    public static IReadOnlyList<AppUse> WithMeasures(IEnumerable<AppUse> apps, IEnumerable<AppMeasure> measures)
    {
        var byName = Merge(measures.Where(m => m.TotalBytesPerSecond >= 1000)
            .Select(m => new AppUse(m.Name, 0, m.TotalBytesPerSecond))).ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);
        var list = apps.Select(a => byName.Remove(a.Name, out var m) ? a with { BytesPerSecond = m.BytesPerSecond } : a).ToList();
        list.AddRange(byName.Values);
        return list;
    }

    /// <summary>A program "hogs" the connection when it uses at least this much and at least half of all traffic.</summary>
    public const double HogMinMbps = 2;

    /// <summary>The programs that use the most first. Measured traffic wins over the number of connections.</summary>
    public static IReadOnlyList<AppUse> Top(IEnumerable<AppUse> apps, int count) => apps
        .Where(a => a.Connections > 0 || a.BytesPerSecond > 0)
        .OrderByDescending(a => a.BytesPerSecond ?? -1)
        .ThenByDescending(a => a.Connections)
        .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
        .Take(count)
        .ToList();

    public static bool IsHogging(AppUse app, IEnumerable<AppUse> all)
    {
        if (app.Mbps is not { } mbps || mbps < HogMinMbps) return false;
        var total = all.Sum(a => a.Mbps ?? 0);
        return total > 0 && mbps / total >= 0.5;
    }

    /// <summary>Joins the rows of one program (a browser has many processes) into one line.</summary>
    public static IReadOnlyList<AppUse> Merge(IEnumerable<AppUse> rows) => rows
        .GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
        .Select(g => new AppUse(g.First().Name, g.Sum(r => r.Connections),
            g.Any(r => r.BytesPerSecond.HasValue) ? g.Sum(r => r.BytesPerSecond ?? 0) : null))
        .ToList();
}

/// <summary>One line of the measure report: a program, its speeds in Mbps, and its share of all traffic.</summary>
public sealed record ReportRow(string Name, double DownMbps, double UpMbps, double SharePercent, bool Hogging)
{
    public double TotalMbps => DownMbps + UpMbps;

    /// <summary>"12 Mbps", "0.4 Mbps", or "Under 0.1 Mbps" for a trickle.</summary>
    public static string Speed(double mbps) => mbps < 0.05 ? "Under 0.1 Mbps" : Rating.Format(Metric.Download, mbps);
}

/// <summary>The plain report after Measure Each App: every program that used the internet, busiest first.</summary>
public sealed record MeasureReport(IReadOnlyList<ReportRow> Rows, int Seconds)
{
    public double TotalMbps => Rows.Sum(r => r.TotalMbps);

    public static MeasureReport From(IEnumerable<AppMeasure> measures, int seconds)
    {
        var merged = measures
            .GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Name: g.First().Name, Down: g.Sum(m => m.DownBytesPerSecond) * 8 / 1_000_000, Up: g.Sum(m => m.UpBytesPerSecond) * 8 / 1_000_000))
            .Where(m => m.Down + m.Up > 0)
            .OrderByDescending(m => m.Down + m.Up).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var total = merged.Sum(m => m.Down + m.Up);
        var rows = merged.Select(m =>
        {
            var share = total > 0 ? 100 * (m.Down + m.Up) / total : 0;
            return new ReportRow(m.Name, m.Down, m.Up, share, m.Down + m.Up >= AppTraffic.HogMinMbps && share >= 50);
        }).ToList();
        return new MeasureReport(rows, seconds);
    }

    /// <summary>The one line at the top of the report.</summary>
    public string Headline
    {
        get
        {
            if (Rows.Count == 0) return "No program used the internet during the measure.";
            var top = Rows[0];
            if (top.Hogging) return $"{top.Name} uses most of your internet: {top.SharePercent:0} % of all traffic.";
            if (TotalMbps < 1) return "Your internet is quiet. No program uses much right now.";
            return $"No single program hogs your internet. The busiest is {top.Name}.";
        }
    }

    /// <summary>The soft line under the headline.</summary>
    public string Line(DateTime when)
    {
        var programs = Rows.Count == 1 ? "1 program" : $"{Rows.Count} programs";
        return $"Measured at {when:HH:mm} for {Seconds} seconds: {programs}, {ReportRow.Speed(TotalMbps)} in total.";
    }
}

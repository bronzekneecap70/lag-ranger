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

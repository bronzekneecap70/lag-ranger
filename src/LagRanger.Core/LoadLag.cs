namespace LagRanger.Core;

/// <summary>Lag under load: how much the ping rises while the speed test fills the line ("bufferbloat").</summary>
public static class LoadLag
{
    /// <summary>At least this many pings must come back during the test, or the rise is not known.</summary>
    public const int MinSamples = 6;

    /// <summary>
    /// The rise in ms: the median ping under load minus the quiet ping (never below 0). The first second of the
    /// test is skipped (the line is not full yet). null when there is no quiet ping or too few pings.
    /// </summary>
    public static double? Rise(double? idleMs, IReadOnlyList<double> loaded)
    {
        if (idleMs is not { } idle) return null;
        var used = loaded.Skip(4).ToList(); // pings come every 250 ms: skip the first second
        if (used.Count < MinSamples) return null;
        return Math.Max(0, CheckHistory.Median(used) - idle);
    }
}

namespace LagRanger.Core;

/// <summary>The result of a row of pings to one place.</summary>
/// <param name="Sent">Pings sent.</param>
/// <param name="Received">Pings that came back.</param>
/// <param name="AverageMs">Average round-trip time of the pings that came back (0 when none came back).</param>
/// <param name="JitterMs">Average change between two pings in a row that came back.</param>
public sealed record PingStats(int Sent, int Received, double AverageMs, double MinMs, double MaxMs, double JitterMs)
{
    public double LossPercent => Sent == 0 ? 0 : 100.0 * (Sent - Received) / Sent;

    public bool NoAnswer => Sent > 0 && Received == 0;

    /// <summary>Builds the stats from round-trip times in send order. null = the ping did not come back.</summary>
    public static PingStats From(IReadOnlyList<double?> samples)
    {
        var received = samples.Where(s => s.HasValue).Select(s => s!.Value).ToList();
        if (received.Count == 0) return new PingStats(samples.Count, 0, 0, 0, 0, 0);
        double jitter = 0;
        for (var i = 1; i < received.Count; i++) jitter += Math.Abs(received[i] - received[i - 1]);
        if (received.Count > 1) jitter /= received.Count - 1;
        return new PingStats(samples.Count, received.Count, received.Average(), received.Min(), received.Max(), jitter);
    }
}

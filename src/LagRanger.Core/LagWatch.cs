namespace LagRanger.Core;

/// <summary>One second of Lag Watch: the ping to the router and to the internet server (null = no answer).</summary>
public sealed record WatchSample(DateTime Time, double? RouterMs, double? InternetMs);

/// <summary>Where a lag spike started: inside the home (the router was slow too) or past the router.</summary>
public enum SpikePlace { Home, Internet, Unknown }

/// <summary>A lag spike: a few seconds in a row with a high ping or lost pings.</summary>
public sealed record LagSpike(DateTime Start, DateTime End, double? WorstMs, int Lost, SpikePlace Place)
{
    public TimeSpan Length => End - Start + TimeSpan.FromSeconds(1);

    /// <summary>"Lost pings" when nothing came back, else "Worst 420 ms" (plus lost pings when some were lost).</summary>
    public string What => WorstMs is { } w
        ? (Lost > 0 ? $"Worst {w:0} ms, {Lost} lost" : $"Worst {w:0} ms")
        : $"{Lost} lost {(Lost == 1 ? "ping" : "pings")}";

    public string PlaceText => Place switch
    {
        SpikePlace.Home => "Inside your home",
        SpikePlace.Internet => "Past your router",
        _ => "Not known",
    };

    /// <summary>Long or lossy spikes are bad, short ones only okay.</summary>
    public Level Level => Lost >= 3 || Length.TotalSeconds >= 5 || WorstMs >= 300 ? Level.Bad : Level.Fair;
}

/// <summary>
/// Lag Watch: pings once a second for as long as the user wants and finds the lag spikes. Online, the main line is
/// the ping to an internet server and the router ping tells where a spike starts. Offline, only the router is pinged.
/// </summary>
public sealed class LagWatchLog
{
    /// <summary>At most 12 hours of samples (one per second); older samples drop off.</summary>
    public const int MaxSamples = 12 * 3600;

    /// <summary>A ping counts as a spike when it is this much above the usual ping, and at least <see cref="SpikeMinMs"/>.</summary>
    public const double SpikeAboveUsualMs = 50, SpikeMinMs = 80;

    /// <summary>A router ping above this, or lost, during a spike means the spike starts inside the home.</summary>
    public const double RouterSlowMs = 30;

    private readonly List<WatchSample> _samples = new();

    public LagWatchLog(bool internet) => Internet = internet;

    /// <summary>True: the main line is the internet ping. False (offline): the router ping.</summary>
    public bool Internet { get; }

    public IReadOnlyList<WatchSample> Samples => _samples;

    /// <summary>True once the router answered at least once (a router that never answers says nothing about the home).</summary>
    private bool _routerAnswers;

    public void Add(WatchSample sample)
    {
        _routerAnswers |= sample.RouterMs is not null;
        _samples.Add(sample);
        if (_samples.Count > MaxSamples) _samples.RemoveRange(0, _samples.Count - MaxSamples);
    }

    public double? Main(WatchSample s) => Internet ? s.InternetMs : s.RouterMs;

    public TimeSpan Duration => _samples.Count == 0 ? TimeSpan.Zero : _samples[^1].Time - _samples[0].Time + TimeSpan.FromSeconds(1);

    /// <summary>The usual ping: the median of the pings that came back.</summary>
    public double? Usual
    {
        get
        {
            var ok = _samples.Select(Main).Where(v => v.HasValue).Select(v => v!.Value).ToList();
            return ok.Count == 0 ? null : CheckHistory.Median(ok);
        }
    }

    /// <summary>The ping above which a sample counts as a spike.</summary>
    public double SpikeLine => Math.Max(SpikeMinMs, (Usual ?? 0) + SpikeAboveUsualMs);

    public double LostPercent => _samples.Count == 0 ? 0 : 100.0 * _samples.Count(s => Main(s) is null) / _samples.Count;

    /// <summary>The spikes, oldest first. Bad seconds less than 3 seconds apart join into one spike.</summary>
    public IReadOnlyList<LagSpike> Spikes
    {
        get
        {
            var line = SpikeLine;
            var spikes = new List<LagSpike>();
            List<WatchSample>? current = null;
            DateTime lastBad = default;
            foreach (var s in _samples)
            {
                var v = Main(s);
                var bad = v is null || v > line;
                if (!bad) continue;
                if (current is not null && (s.Time - lastBad).TotalSeconds > 3)
                {
                    spikes.Add(Build(current));
                    current = null;
                }
                (current ??= new List<WatchSample>()).Add(s);
                lastBad = s.Time;
            }
            if (current is not null) spikes.Add(Build(current));
            return spikes;
        }
    }

    private LagSpike Build(List<WatchSample> bad)
    {
        var values = bad.Select(Main).Where(v => v.HasValue).Select(v => v!.Value).ToList();
        var lost = bad.Count(s => Main(s) is null);
        // The router silent or slow in at least half of the bad seconds: the spike starts inside the home.
        var place = !Internet ? SpikePlace.Home
            : !_routerAnswers ? SpikePlace.Unknown
            : bad.Count(s => s.RouterMs is null || s.RouterMs > RouterSlowMs) * 2 >= bad.Count ? SpikePlace.Home : SpikePlace.Internet;
        return new LagSpike(bad[0].Time, bad[^1].Time, values.Count == 0 ? null : values.Max(), lost, place);
    }

    /// <summary>The short line at the top: how long, how many spikes, the usual ping.</summary>
    public string Summary
    {
        get
        {
            if (_samples.Count == 0) return "Not started yet.";
            var how = Length(Duration);
            var usual = Usual is { } u ? $" Usual ping {u:0} ms." : " No ping came back.";
            var spikes = Spikes;
            if (spikes.Count == 0) return $"No lag spikes in {how}.{usual}";
            var worst = spikes.OrderByDescending(s => s.Level).ThenByDescending(s => s.WorstMs ?? double.MaxValue).First();
            var count = spikes.Count == 1 ? "1 lag spike" : $"{spikes.Count} lag spikes";
            return $"{count} in {how}. The worst at {worst.Start:HH:mm:ss}.{usual}";
        }
    }

    /// <summary>Where most spikes start, as advice (null when there are none or it is not clear).</summary>
    public string? Advice
    {
        get
        {
            var spikes = Spikes;
            if (spikes.Count == 0) return null;
            var home = spikes.Count(s => s.Place == SpikePlace.Home);
            var net = spikes.Count(s => s.Place == SpikePlace.Internet);
            if (!Internet) return "Your router was slow or did not answer at these times: the trouble is inside your home (often Wi-Fi). See Fix Common Problems.";
            if (home > net) return "Most spikes start inside your home: Wi-Fi or another device on your network. See Fix Common Problems.";
            if (net > home) return "Most spikes start past your router: your provider or further away. If they come every evening, tell your provider the times.";
            return null;
        }
    }

    /// <summary>"45 s", "12 min", "1 h 5 min".</summary>
    public static string Length(TimeSpan t) => t.TotalMinutes < 1 ? $"{Math.Max(1, (int)t.TotalSeconds)} s"
        : t.TotalHours < 1 ? $"{(int)t.TotalMinutes} min"
        : $"{(int)t.TotalHours} h {t.Minutes} min";
}

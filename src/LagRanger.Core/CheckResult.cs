namespace LagRanger.Core;

/// <summary>Where a connection problem most likely is.</summary>
/// RouterSilent = offline check, the router is there but does not answer pings (many routers do not).
/// SpeedOnly = the user switched the ping test off, so Lag Ranger cannot tell where a slow speed starts.
/// PingBlocked = the speed test works, but the internet servers do not answer pings (some work, school or VPN networks).
/// LoadOnly = everything is fine while the line is quiet; only the lag under load is high.
public enum ProblemPlace { None, HomeNetwork, Internet, NoInternet, NoNetwork, RouterSilent, SpeedOnly, PingBlocked, LoadOnly }

/// <summary>One line on the result card.</summary>
public sealed record ResultLine(Metric Kind, double Value)
{
    public Level Level => Rating.Rate(Kind, Value);
    public string Name => Rating.Name(Kind);
    public string Text => Rating.Format(Kind, Value);
    public string Tag => Rating.Tag(Level);
}

/// <summary>
/// Everything one Run Check found. Router = pings to the user's own router (home network).
/// Internet = pings to large public servers. Speeds are null when the speed test did not run.
/// HomeOnly = the user is offline: only the router was checked, and Internet holds the router's pings.
/// PingRun = false when the user switched the ping test off (then Internet holds no pings).
/// SpeedFailed = a speed test was ticked but the speed test server did not answer.
/// </summary>
public sealed record CheckResult(PingStats? Router, PingStats Internet, double? DownloadMbps, double? UploadMbps, LinkKind Link,
    bool HomeOnly = false, bool PingRun = true, bool SpeedFailed = false, double? LoadLagMs = null)
{
    /// <summary>Data came through the speed test, but the internet servers never answered a ping.</summary>
    private bool PingBlocked => !HomeOnly && PingRun && Internet.NoAnswer && (DownloadMbps > 0 || UploadMbps > 0);

    /// <summary>The short result: ping, packet loss and speed (owner pick 1A). Jitter shows under "More info".</summary>
    public IReadOnlyList<ResultLine> MainLines
    {
        get
        {
            var lines = new List<ResultLine>();
            if (RouterSilent) return lines; // no numbers to show: the router only stays quiet
            if (PingRun && !PingBlocked)
            {
                if (!Internet.NoAnswer) lines.Add(new ResultLine(Metric.Ping, Internet.AverageMs));
                lines.Add(new ResultLine(Metric.PacketLoss, Internet.LossPercent));
            }
            if (DownloadMbps is { } down) lines.Add(new ResultLine(Metric.Download, down));
            // Upload only: it is the one number, so it shows at once.
            if (DownloadMbps is null && UploadMbps is { } up) lines.Add(new ResultLine(Metric.Upload, up));
            if (LoadLagMs is { } load) lines.Add(new ResultLine(Metric.LoadLag, load));
            return lines;
        }
    }

    /// <summary>The extra lines behind "More info".</summary>
    public IReadOnlyList<ResultLine> MoreLines
    {
        get
        {
            var lines = new List<ResultLine>();
            if (PingRun && Internet.Received > 1) lines.Add(new ResultLine(Metric.Jitter, Internet.JitterMs));
            if (DownloadMbps is not null && UploadMbps is { } up) lines.Add(new ResultLine(Metric.Upload, up));
            return lines;
        }
    }

    /// <summary>Offline check: the router is known but does not answer pings.</summary>
    private bool RouterSilent => HomeOnly && Link != LinkKind.None && Router is not null && Internet.NoAnswer;

    public Level Overall => Internet.NoAnswer && !PingBlocked ? Level.Bad
        : (Level)Math.Max((int)Rating.Worst(MainLines.Concat(MoreLines).Select(l => l.Level)), (int)(SpeedFailed ? Level.Fair : Level.Good));

    /// <summary>
    /// Where the problem is. When the router itself loses pings or answers slowly, the problem is inside the home
    /// (often Wi-Fi). When the router is fine but the internet servers are not, it is past the router.
    /// </summary>
    public ProblemPlace Place
    {
        get
        {
            if (Link == LinkKind.None) return ProblemPlace.NoNetwork;
            if (PingBlocked) return ProblemPlace.PingBlocked;
            if (!PingRun) return Overall == Level.Good ? ProblemPlace.None : ProblemPlace.SpeedOnly;
            if (HomeOnly)
            {
                if (Router is null) return ProblemPlace.NoNetwork;
                if (RouterSilent) return ProblemPlace.RouterSilent;
                return Overall == Level.Good ? ProblemPlace.None : ProblemPlace.HomeNetwork;
            }
            if (Router is { NoAnswer: true } && Internet.NoAnswer) return ProblemPlace.NoNetwork;
            if (Internet.NoAnswer) return ProblemPlace.NoInternet;
            if (Overall == Level.Good) return ProblemPlace.None;
            if (MainLines.Concat(MoreLines).Where(l => l.Level != Level.Good).All(l => l.Kind == Metric.LoadLag) && !SpeedFailed)
                return ProblemPlace.LoadOnly;
            // A router that never answers pings is set up that way; it says nothing about the home network.
            if (Router is { NoAnswer: false } r && (r.LossPercent > Rating.LossGoodPercent || r.AverageMs > 20 || r.JitterMs > Rating.JitterGoodMs))
                return ProblemPlace.HomeNetwork;
            return ProblemPlace.Internet;
        }
    }

    /// <summary>The one short line at the top of the result (never more than one sentence or two).</summary>
    public string Headline
    {
        get
        {
            switch (Place)
            {
                case ProblemPlace.NoNetwork: return "Your PC is not connected to a network.";
                case ProblemPlace.NoInternet: return "Your network works, but the internet does not answer.";
                case ProblemPlace.RouterSilent: return "Your router does not answer pings.";
                case ProblemPlace.PingBlocked: return "Your internet works, but this network blocks pings.";
                case ProblemPlace.None: return HomeOnly
                    ? "Your home network is fine. Go online to check the internet too."
                    : PingRun ? "Your connection is good for games, calls and streaming." : "Your speed is good.";
            }
            var bad = MainLines.Concat(MoreLines).Where(l => l.Level != Level.Good).ToList();
            if (SpeedFailed && bad.Count == 0) return "Lag Ranger could not measure your speed: the speed test server did not answer.";
            var worst = MainLines.Concat(MoreLines).OrderByDescending(l => l.Level).ThenBy(l => (int)l.Kind).First();
            var what = worst.Kind switch
            {
                Metric.PacketLoss => "Some data gets lost on the way. That causes lag spikes.",
                Metric.Ping => "Your ping is high. Games react late.",
                Metric.Jitter => "Your ping jumps up and down. Games can stutter.",
                Metric.Download => "Your download speed is low. Streams and downloads are slow.",
                Metric.LoadLag => "Your ping rises a lot when the internet is busy. Games lag while something downloads or uploads.",
                _ => "Your upload speed is low. Calls and streams can break up.",
            };
            return what;
        }
    }

    /// <summary>The line under the headline: where the problem is.</summary>
    public string? PlaceText => Place switch
    {
        ProblemPlace.HomeNetwork => "The problem starts between your PC and your router, inside your home.",
        ProblemPlace.Internet => "Your home network is fine. The problem is past your router, at your internet provider or further away.",
        ProblemPlace.NoNetwork => "Check the cable or the Wi-Fi connection.",
        ProblemPlace.NoInternet => "Restart your router. If that does not help, ask your internet provider.",
        ProblemPlace.RouterSilent => "Many routers are set up like this. Go online for a full check.",
        ProblemPlace.LoadOnly => "Your connection is fine while it is quiet. The lag comes when the line is full.",
        ProblemPlace.PingBlocked => "Some work, school and VPN networks do not let pings through. The speed numbers are still right.",
        ProblemPlace.SpeedOnly => "Tick \"Ping and packet loss\" too, and Lag Ranger finds where the problem starts.",
        _ => null,
    };

    /// <summary>Megabits per second from a byte count and a time.</summary>
    public static double Mbps(long bytes, TimeSpan time) =>
        time <= TimeSpan.Zero ? 0 : bytes * 8 / 1_000_000.0 / time.TotalSeconds;
}

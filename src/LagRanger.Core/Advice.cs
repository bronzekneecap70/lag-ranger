namespace LagRanger.Core;

/// <summary>What a fix button does. Lag Ranger itself changes nothing: a button only opens a page.</summary>
public enum FixAction { None, OpenWiFiSettings, OpenNetworkSettings, OpenAppsPage, GoOnline, MeasureApps, RunCheck, OpenConnectionPage }

/// <summary>One likely cause of a problem: what it is, why it causes the problem, and what the user can do.</summary>
public sealed record Fix(string Id, string Cause, string Why, string Todo, FixAction Action = FixAction.None)
{
    public string? ActionText => Action switch
    {
        FixAction.OpenWiFiSettings => "Open Wi-Fi Settings",
        FixAction.OpenNetworkSettings => "Open Network Settings",
        FixAction.OpenAppsPage => "What Uses My Internet",
        FixAction.GoOnline => "Go Online",
        FixAction.MeasureApps => "Measure Each App",
        FixAction.RunCheck => "Run Check",
        FixAction.OpenConnectionPage => "Wi-Fi or Cable",
        _ => null,
    };
}

/// <summary>
/// Causes and fixes for what a check found, most likely first. The order uses what Lag Ranger measured:
/// for example a weak Wi-Fi signal puts "Weak Wi-Fi signal" at the top. Plain words, one line each.
/// </summary>
public static class Advice
{
    public const int Max = 5;

    public static IReadOnlyList<Fix> For(CheckResult r, LinkInfo link)
    {
        var list = new List<Fix>();
        var wifi = link.Kind == LinkKind.WiFi;

        switch (r.Place)
        {
            case ProblemPlace.NoNetwork:
                if (wifi || link.Kind == LinkKind.None) list.Add(WiFiOff);
                list.Add(LooseCable);
                list.Add(AdapterOff);
                list.Add(RouterRestart);
                break;
            case ProblemPlace.NoInternet:
                list.Add(ProviderDown);
                list.Add(RouterRestart);
                list.Add(ModemLights);
                break;
            case ProblemPlace.RouterSilent:
                list.Add(RouterQuiet);
                break;
            case ProblemPlace.HomeNetwork:
                if (wifi)
                {
                    if (link.SignalLevel is Level.Bad or Level.Fair) list.Add(WeakSignal(link.SignalPercent!.Value));
                    list.Add(TryCable);
                    list.Add(Interference);
                    if (link.SignalLevel is not (Level.Bad or Level.Fair)) list.Add(FarFromRouter);
                }
                else
                {
                    list.Add(BadCable);
                }
                list.Add(BusyNetwork);
                list.Add(RouterRestart);
                break;
            case ProblemPlace.SpeedOnly:
            case ProblemPlace.PingBlocked:
            case ProblemPlace.LoadOnly:
                AddForLines(r, list);
                list.Add(RouterRestart);
                break;
            case ProblemPlace.Internet:
                AddForLines(r, list);
                list.Add(ProviderBusy);
                list.Add(RouterRestart);
                list.Add(CallProvider);
                break;
        }
        return list.DistinctBy(f => f.Id).Take(Max).ToList();
    }

    /// <summary>Causes past the router, from the worst measured line down.</summary>
    private static void AddForLines(CheckResult r, List<Fix> list)
    {
        var bad = r.MainLines.Concat(r.MoreLines).Where(l => l.Level != Level.Good)
            .OrderByDescending(l => l.Level).ThenBy(l => (int)l.Kind);
        foreach (var line in bad)
        {
            switch (line.Kind)
            {
                case Metric.Ping:
                    list.Add(BusyNetwork);
                    list.Add(FarServer);
                    break;
                case Metric.Jitter:
                    list.Add(BusyNetwork);
                    list.Add(Bufferbloat);
                    break;
                case Metric.LoadLag:
                    list.Add(Bufferbloat);
                    list.Add(BusyNetwork);
                    break;
                case Metric.PacketLoss:
                    list.Add(LineTrouble);
                    break;
                case Metric.Download:
                    list.Add(BusyNetwork);
                    list.Add(SlowPlan);
                    break;
                case Metric.Upload:
                    list.Add(Uploads);
                    list.Add(SlowPlan);
                    break;
            }
        }
    }

    // ---- The causes (one line each: what, why, what to do) ----

    public static readonly Fix WiFiOff = new("wifi-off", "Wi-Fi is off or not connected",
        "Airplane mode or a lost Wi-Fi connection cuts the PC off from the router.",
        "Turn Wi-Fi on and connect to your network.", FixAction.OpenWiFiSettings);

    public static readonly Fix LooseCable = new("loose-cable", "Cable unplugged or loose",
        "A network cable that is not pushed in fully connects and disconnects.",
        "Push the cable in at the PC and at the router until it clicks.");

    public static readonly Fix AdapterOff = new("adapter-off", "Network adapter is turned off",
        "Windows can switch the adapter off, then the PC has no network.",
        "Open Network Settings and check that the adapter is turned on.", FixAction.OpenNetworkSettings);

    public static readonly Fix RouterRestart = new("router-restart", "The router needs a restart",
        "Routers that run for weeks can slow down or drop data.",
        "Unplug the router for 30 seconds, plug it in, and wait 2 minutes.");

    public static readonly Fix ProviderDown = new("provider-down", "Your internet provider has an outage",
        "Your router answers, but nothing past it does.",
        "Check your provider's status page on your phone (mobile data).");

    public static readonly Fix ModemLights = new("modem-lights", "The modem lost its signal",
        "A red or blinking internet light on the modem means no line to your provider.",
        "Check the cable from the wall to the modem. Then call your provider.");

    public static readonly Fix RouterQuiet = new("router-quiet", "Your router does not answer pings",
        "Many routers are set up like this. It is not a fault.",
        "Go online, so Lag Ranger can check the internet too.", FixAction.GoOnline);

    public static Fix WeakSignal(int percent) => new("weak-signal", $"Weak Wi-Fi signal ({percent} %)",
        "Walls, floors and distance weaken Wi-Fi. A weak signal loses data and sends it again.",
        "Move the PC or the router closer, with fewer walls between them.", FixAction.OpenWiFiSettings);

    public static readonly Fix TryCable = new("try-cable", "Wi-Fi is less steady than a cable",
        "Wi-Fi shares the air with other devices and networks. A cable does not.",
        "Plug in a network cable for a test. If the lag goes away, use the cable for games.");

    public static readonly Fix Interference = new("interference", "Busy Wi-Fi channel",
        "Neighbors' networks, microwaves and Bluetooth use the same 2.4 GHz air.",
        "Connect to your router's 5 GHz network if it has one (often named with \"5G\").", FixAction.OpenWiFiSettings);

    public static readonly Fix FarFromRouter = new("far-router", "Router in a bad place",
        "A router in a cupboard, on the floor or behind a TV sends a weaker signal.",
        "Put the router high up and in the open, near the middle of your home.");

    public static readonly Fix BadCable = new("bad-cable", "Damaged cable or port",
        "A bent or old cable, or a bad router port, loses data.",
        "Try a different cable and a different port on the router.");

    public static readonly Fix BusyNetwork = new("busy-network", "Something else uses your internet",
        "Downloads, updates, cloud backup or 4K streams on this PC or others fill the line.",
        "See what uses your internet now, then pause big downloads while you play.", FixAction.OpenAppsPage);

    public static readonly Fix FarServer = new("far-server", "The game server is far away",
        "Every 1,000 km of distance adds about 10 ms of ping.",
        "In the game, choose the server region nearest to you.");

    public static readonly Fix Bufferbloat = new("bufferbloat", "The router queues data when the line is full",
        "When a download fills the line, game data waits in a queue. Ping jumps up and down.",
        "Pause big downloads while you play. If your router has \"Smart Queue\", \"SQM\", QoS or \"gaming mode\", turn it on in the router's app or web page.");

    public static readonly Fix LineTrouble = new("line-trouble", "Trouble on your provider's line",
        "Data that gets lost past your router is lost on the line or at your provider.",
        "Restart the modem and router. If it stays, call your provider and tell them the packet loss %.");

    public static readonly Fix SlowPlan = new("slow-plan", "Your internet plan is slow, or the evening is busy",
        "Your speed cannot be higher than your plan. In the evening, many people share the line.",
        "Compare the result with your plan. Run another check in the morning.");

    public static readonly Fix Uploads = new("uploads", "Something uploads a lot",
        "Cloud backup, photo sync and streaming send data up and fill a small upload line.",
        "See what uses your internet now, then pause backups while you play.", FixAction.OpenAppsPage);

    public static readonly Fix ProviderBusy = new("provider-busy", "Your provider is busy",
        "Your home network is fine, so the slowdown is at your provider or further away.",
        "Run another check later. If it is always bad, call your provider.");

    public static readonly Fix CallProvider = new("call-provider", "A fault your provider must fix",
        "Some line faults only your provider can find.",
        "Call your provider. Tell them your ping, packet loss and speed from this check.");
}

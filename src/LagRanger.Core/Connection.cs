namespace LagRanger.Core;

/// <summary>How the PC is connected to the network.</summary>
public enum LinkKind { None, Cable, WiFi, Other }

/// <summary>
/// The network connection the PC uses now. SignalPercent is the Wi-Fi signal (0 to 100), null for a cable
/// or when Windows does not tell. LinkMbps is the speed between the PC and the router, not the internet speed.
/// </summary>
public sealed record LinkInfo(LinkKind Kind, string AdapterName, double? LinkMbps, int? SignalPercent, string? WiFiBand)
{
    public static readonly LinkInfo NotConnected = new(LinkKind.None, "", null, null, null);

    public string KindText => Kind switch
    {
        LinkKind.Cable => "Cable",
        LinkKind.WiFi => "Wi-Fi",
        LinkKind.Other => "Other",
        _ => "Not connected",
    };

    public Level? SignalLevel => SignalPercent switch
    {
        null => null,
        >= 70 => Level.Good,
        >= 45 => Level.Fair,
        _ => Level.Bad,
    };

    /// <summary>One short tip about Wi-Fi or cable. Null when there is nothing to say.</summary>
    public string? Tip(CheckResult? last = null)
    {
        if (Kind == LinkKind.Cable) return "You use a cable. That is the most stable choice for games.";
        if (Kind != LinkKind.WiFi) return null;
        if (last?.Place == ProblemPlace.HomeNetwork)
            return "Your Wi-Fi loses data. Plug in a cable for a test: if the problem goes away, the Wi-Fi is the cause.";
        return SignalLevel switch
        {
            Level.Bad => "Your Wi-Fi signal is weak. Move closer to the router or use a cable.",
            Level.Fair => "Your Wi-Fi signal is OK. A cable is steadier for games.",
            _ => "Your Wi-Fi signal is strong. For games, a cable is still the steadiest choice.",
        };
    }
}

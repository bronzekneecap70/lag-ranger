namespace LagRanger.Core;

/// <summary>
/// The "What's New" pop-up after an update (family rule 24): a few plain lines per version, newest version first.
/// Every release adds its lines here (a test checks that the program's own version has lines).
/// </summary>
public static class WhatsNew
{
    public static readonly IReadOnlyList<(string Version, IReadOnlyList<string> Lines)> Notes = new (string, IReadOnlyList<string>)[]
    {
        ("1.1.3", new[]
        {
            "Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).",
        }),
        ("1.1.2", new[]
        {
            "Safety fix: the Measure Each App helper (it runs with admin rights) now writes only a new result file in Lag Ranger's own folder.",
        }),
        ("1.1.1", new[]
        {
            "Speed test: when one connection to the speed test server stops early, the test still gives your speed.",
            "What Uses My Internet: program names stay right after Windows gives a closed program's number to a new one.",
            "Lag Watch: going offline now stops a watch that pings the internet. Offline, Lag Ranger talks only to your router.",
            "Lag Watch: offline with no router found, Lag Ranger now tells you so instead of showing one long lag spike.",
            "This What's New window, after every update.",
        }),
        ("1.1.0", new[]
        {
            "Lag Watch: a ping every second for as long as you want, with a list of every lag spike and where it started.",
            "Lag under load: Run Check shows how much your ping rises while the line is busy.",
            "Game Server Ping: find the game server region with the lowest lag for you.",
        }),
    };

    /// <summary>
    /// The lines of every version after <paramref name="lastVersion"/> up to <paramref name="current"/>, newest first.
    /// Without a last version: only the current version's lines.
    /// </summary>
    public static IReadOnlyList<(string Version, IReadOnlyList<string> Lines)> Since(string? lastVersion, string current)
    {
        if (!Version.TryParse(current, out var now)) return Array.Empty<(string, IReadOnlyList<string>)>();
        Version? last = lastVersion is not null && Version.TryParse(lastVersion, out var l) ? l : null;
        return Notes.Where(n => Version.TryParse(n.Version, out var v) && v <= now && (last is null ? v == now : v > last)).ToList();
    }
}

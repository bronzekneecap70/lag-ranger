namespace LagRanger.Core;

/// <summary>A game server region: a big cloud data center that many online games use.</summary>
public sealed record ServerRegion(string Id, string Name, string Area, string Host);

/// <summary>The measured lag to one region (null = no answer).</summary>
public sealed record RegionResult(ServerRegion Region, double? Ms)
{
    public Level? Level => Ms is { } ms ? Rating.Rate(Metric.Ping, ms) : null;
}

/// <summary>
/// Game Server Ping: the lag from this PC to the server regions of Amazon Web Services, where many online games
/// run their servers. Lag Ranger opens a normal secure connection to each region's public service address and times
/// it (many servers do not answer pings). Nothing is sent but the connection itself.
/// </summary>
public static class GameServers
{
    public static readonly IReadOnlyList<ServerRegion> All = new ServerRegion[]
    {
        R("us-east-1", "US East (Virginia)", "North America"),
        R("us-east-2", "US East (Ohio)", "North America"),
        R("us-west-1", "US West (California)", "North America"),
        R("us-west-2", "US West (Oregon)", "North America"),
        R("ca-central-1", "Canada (Montreal)", "North America"),
        R("sa-east-1", "Brazil (São Paulo)", "South America"),
        R("eu-west-1", "Ireland", "Europe"),
        R("eu-west-2", "UK (London)", "Europe"),
        R("eu-west-3", "France (Paris)", "Europe"),
        R("eu-central-1", "Germany (Frankfurt)", "Europe"),
        R("eu-north-1", "Sweden (Stockholm)", "Europe"),
        R("ap-south-1", "India (Mumbai)", "Asia"),
        R("ap-southeast-1", "Singapore", "Asia"),
        R("ap-northeast-1", "Japan (Tokyo)", "Asia"),
        R("ap-northeast-2", "South Korea (Seoul)", "Asia"),
        R("ap-southeast-2", "Australia (Sydney)", "Oceania"),
    };

    public static readonly IReadOnlyList<string> Areas = new[] { "North America", "South America", "Europe", "Asia", "Oceania" };

    private static ServerRegion R(string id, string name, string area) => new(id, name, area, $"dynamodb.{id}.amazonaws.com");

    /// <summary>The region with the lowest lag (null when none answered).</summary>
    public static RegionResult? Best(IEnumerable<RegionResult> results) =>
        results.Where(r => r.Ms is not null).OrderBy(r => r.Ms).FirstOrDefault();

    /// <summary>The line at the top of the results.</summary>
    public static string Headline(IReadOnlyList<RegionResult> results)
    {
        if (Best(results) is not { } best) return "No server region answered. Check your internet connection.";
        return $"Your best region: {best.Region.Name}, {best.Ms:0} ms.";
    }
}

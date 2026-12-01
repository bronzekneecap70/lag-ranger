namespace LagRanger.Core;

/// <summary>How good one measured value is. The program shows it as an Aussie word plus a color.</summary>
public enum Level { Good, Fair, Bad }

/// <summary>What one value of a check measures.</summary>
public enum Metric { Ping, Jitter, PacketLoss, Download, Upload }

/// <summary>
/// Limits for each value. They are set for online games and video calls, the most demanding everyday use.
/// A value on the limit counts as the better level.
/// </summary>
public static class Rating
{
    public const double PingGoodMs = 40, PingFairMs = 80;
    public const double JitterGoodMs = 8, JitterFairMs = 20;
    public const double LossGoodPercent = 0.5, LossFairPercent = 2;
    public const double DownloadGoodMbps = 50, DownloadFairMbps = 15;
    public const double UploadGoodMbps = 10, UploadFairMbps = 3;

    public static Level Rate(Metric measure, double value) => measure switch
    {
        Metric.Ping => LowIsGood(value, PingGoodMs, PingFairMs),
        Metric.Jitter => LowIsGood(value, JitterGoodMs, JitterFairMs),
        Metric.PacketLoss => LowIsGood(value, LossGoodPercent, LossFairPercent),
        Metric.Download => HighIsGood(value, DownloadGoodMbps, DownloadFairMbps),
        Metric.Upload => HighIsGood(value, UploadGoodMbps, UploadFairMbps),
        _ => throw new ArgumentOutOfRangeException(nameof(measure)),
    };

    private static Level LowIsGood(double value, double good, double fair) =>
        value <= good ? Level.Good : value <= fair ? Level.Fair : Level.Bad;

    private static Level HighIsGood(double value, double good, double fair) =>
        value >= good ? Level.Good : value >= fair ? Level.Fair : Level.Bad;

    /// <summary>The tag on a result line.</summary>
    public static string Tag(Level level) => level switch
    {
        Level.Good => "BONZER",
        Level.Fair => "DODGY",
        _ => "CROOK",
    };

    /// <summary>The hover text of a tag.</summary>
    public static string TagHelp(Level level) => level switch
    {
        Level.Good => "Bonzer (Aussie for great): this value is good for games, calls and streaming.",
        Level.Fair => "Dodgy (Aussie for not quite right): this value works, but you can notice it in fast games or calls.",
        _ => "Crook (Aussie for sick): this value causes problems you can feel, like lag, freezes or slow loading.",
    };

    /// <summary>The name of a value, as shown on the result card.</summary>
    public static string Name(Metric measure) => measure switch
    {
        Metric.Ping => "Ping",
        Metric.Jitter => "Jitter",
        Metric.PacketLoss => "Packet loss",
        Metric.Download => "Download",
        Metric.Upload => "Upload",
        _ => measure.ToString(),
    };

    /// <summary>What a value means, in plain words (the (i) mark next to the name).</summary>
    public static string Help(Metric measure) => measure switch
    {
        Metric.Ping => $"The time a small message needs to go to a server and back. Lower is better. Good: up to {PingGoodMs:0} ms.",
        Metric.Jitter => $"How much the ping jumps up and down. Jumps make games stutter and voices break up. Good: up to {JitterGoodMs:0} ms.",
        Metric.PacketLoss => "Messages that never arrive. Even a little loss causes lag spikes and rubber-banding in games. Good: 0 %.",
        Metric.Download => $"How fast data comes in: streams, downloads, game updates. Good: {DownloadGoodMbps:0} Mbps or more.",
        Metric.Upload => $"How fast data goes out: your voice and camera in calls, streaming, cloud backup. Good: {UploadGoodMbps:0} Mbps or more.",
        _ => "",
    };

    /// <summary>The value with its unit, for example "24 ms", "2 %", "18 Mbps".</summary>
    public static string Format(Metric measure, double value) => measure switch
    {
        Metric.Ping or Metric.Jitter => $"{Math.Round(value):0} ms",
        Metric.PacketLoss => value is > 0 and < 1 ? $"{value:0.0} %" : $"{Math.Round(value):0} %",
        _ => value < 10 ? $"{value:0.0} Mbps" : $"{Math.Round(value):0} Mbps",
    };

    public static Level Worst(IEnumerable<Level> levels) => levels.DefaultIfEmpty(Level.Good).Max();
}

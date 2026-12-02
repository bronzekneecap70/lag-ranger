namespace LagRanger.Core;

/// <summary>How good one measured value is. The program shows it as a plain word (Good, Okay, Bad) plus a color.</summary>
public enum Level { Good, Fair, Bad }

/// <summary>What one value of a check measures.</summary>
public enum Metric { Ping, Jitter, PacketLoss, Download, Upload, LoadLag }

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
    /// <summary>Lag under load: how much the ping rises while the speed test fills the line (grades A and B are good).</summary>
    public const double LoadGoodMs = 30, LoadFairMs = 200;

    public static Level Rate(Metric measure, double value) => measure switch
    {
        Metric.Ping => LowIsGood(value, PingGoodMs, PingFairMs),
        Metric.Jitter => LowIsGood(value, JitterGoodMs, JitterFairMs),
        Metric.PacketLoss => LowIsGood(value, LossGoodPercent, LossFairPercent),
        Metric.Download => HighIsGood(value, DownloadGoodMbps, DownloadFairMbps),
        Metric.Upload => HighIsGood(value, UploadGoodMbps, UploadFairMbps),
        Metric.LoadLag => LowIsGood(value, LoadGoodMs, LoadFairMs),
        _ => throw new ArgumentOutOfRangeException(nameof(measure)),
    };

    private static Level LowIsGood(double value, double good, double fair) =>
        value <= good ? Level.Good : value <= fair ? Level.Fair : Level.Bad;

    private static Level HighIsGood(double value, double good, double fair) =>
        value >= good ? Level.Good : value >= fair ? Level.Fair : Level.Bad;

    /// <summary>The tag on a result line.</summary>
    public static string Tag(Level level) => level switch
    {
        Level.Good => "GOOD",
        Level.Fair => "OKAY",
        _ => "BAD",
    };

    /// <summary>The hover text of a tag.</summary>
    public static string TagHelp(Level level) => level switch
    {
        Level.Good => "Good: this value is fine for games, calls and streaming.",
        Level.Fair => "Okay: this value works, but you can notice it in fast games or calls.",
        _ => "Bad: this value causes problems you can feel, like lag, freezes or slow loading.",
    };

    /// <summary>The name of a value, as shown on the result card.</summary>
    public static string Name(Metric measure) => measure switch
    {
        Metric.Ping => "Ping",
        Metric.Jitter => "Jitter",
        Metric.PacketLoss => "Packet loss",
        Metric.Download => "Download",
        Metric.Upload => "Upload",
        Metric.LoadLag => "Lag under load",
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
        Metric.LoadLag => "How much your ping rises while the line is busy (measured during the speed test). A big rise means games lag " +
                          "whenever someone downloads or uploads. Many call this \"bufferbloat\". Grades: A+ under 5 ms, A under 30, " +
                          "B under 60, C under 200, D under 400, F 400 ms or more.",
        _ => "",
    };

    /// <summary>The value with its unit, for example "24 ms", "2 %", "18 Mbps".</summary>
    public static string Format(Metric measure, double value) => measure switch
    {
        Metric.Ping or Metric.Jitter => $"{Math.Round(value):0} ms",
        Metric.LoadLag => $"+{Math.Round(Math.Max(0, value)):0} ms (grade {LoadGrade(value)})",
        Metric.PacketLoss => value is > 0 and < 1 ? $"{value:0.0} %" : $"{Math.Round(value):0} %",
        _ => value < 10 ? $"{value:0.0} Mbps" : $"{Math.Round(value):0} Mbps",
    };

    /// <summary>The school grade for lag under load (the scale the well-known bufferbloat tests use).</summary>
    public static string LoadGrade(double riseMs) => riseMs switch
    {
        < 5 => "A+",
        < 30 => "A",
        < 60 => "B",
        < 200 => "C",
        < 400 => "D",
        _ => "F",
    };

    public static Level Worst(IEnumerable<Level> levels) => levels.DefaultIfEmpty(Level.Good).Max();
}

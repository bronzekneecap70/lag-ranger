namespace LagRanger.Core;

/// <summary>The text of a bug report or a feature request. The user sees and can change all of it before Send.</summary>
public static class Reports
{
    public const int MaxLogLines = 60;

    public static string BugText(string description, string version, string windows, IEnumerable<string>? logLines)
    {
        var text = description.Trim() + "\n\n" + $"Lag Ranger {version}\n{windows}";
        if (logLines is null) return text;
        var lines = logLines.TakeLast(MaxLogLines).ToList();
        return lines.Count == 0 ? text : text + "\n\nLog (last lines):\n" + string.Join("\n", lines);
    }

    /// <summary>A short subject from the first line of the text.</summary>
    public static string Subject(string text)
    {
        var first = text.Trim().Split('\n')[0].Trim();
        return first.Length <= 60 ? first : first[..57].TrimEnd() + "...";
    }
}

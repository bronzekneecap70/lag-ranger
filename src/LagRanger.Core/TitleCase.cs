namespace LagRanger.Core;

/// <summary>
/// Family rule: tab and page names are written like book titles. Every word starts with a capital letter,
/// except short articles, conjunctions and prepositions that are not the first word ("Report a Bug").
/// </summary>
public static class TitleCase
{
    private static readonly HashSet<string> SmallWords = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "and", "but", "or", "nor", "for", "so", "yet",
        "as", "at", "by", "in", "of", "on", "to", "up", "via", "vs", "per",
    };

    public static string Apply(string text)
    {
        var words = text.Split(' ');
        for (var i = 0; i < words.Length; i++)
        {
            var w = words[i];
            if (w.Length == 0) continue;
            var lower = w.ToLowerInvariant();
            words[i] = i > 0 && SmallWords.Contains(lower) ? lower : char.ToUpperInvariant(w[0]) + w[1..];
        }
        return string.Join(' ', words);
    }

    public static bool Is(string text) => Apply(text) == text;
}

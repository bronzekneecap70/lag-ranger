using System.Text.Json;

namespace LagRanger.Core;

/// <summary>One release on GitHub, as the self-update needs it.</summary>
public sealed record ReleaseInfo(string Version, string DownloadUrl, long Size, string? Sha256, string? PageUrl = null)
{
    /// <summary>
    /// Reads GitHub's "latest release" answer: the tag ("v1.2.3") and the program's file with its "sha256:" digest.
    /// Null when the release has no such file. Throws <see cref="FormatException"/> on a damaged answer.
    /// </summary>
    public static ReleaseInfo? Parse(string json, string fileName)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var version = (root.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
            var page = root.TryGetProperty("html_url", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString() : null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (!string.Equals(asset.GetProperty("name").GetString(), fileName, StringComparison.OrdinalIgnoreCase)) continue;
                var digest = asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
                var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..].ToLowerInvariant() : null;
                return new ReleaseInfo(version, asset.GetProperty("browser_download_url").GetString()!, asset.GetProperty("size").GetInt64(), sha, page);
            }
            return null;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException("Damaged release answer.", ex);
        }
    }

    /// <summary>True when "1.2.0" is newer than "1.1.9". Bad version text is never newer.</summary>
    public static bool IsNewer(string candidate, string current) =>
        System.Version.TryParse(candidate, out var a) && System.Version.TryParse(current, out var b) && a > b;
}

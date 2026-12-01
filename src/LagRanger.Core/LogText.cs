using System.Text.RegularExpressions;

namespace LagRanger.Core;

/// <summary>
/// The program's log stays on the PC and has no personal data. Before a line is written (and again before a
/// log is shown in a bug report), the Windows user name, the PC name, home folder paths and local network
/// addresses are replaced.
/// </summary>
public static partial class LogText
{
    public static string Clean(string text, string? userName, string? machineName)
    {
        if (string.IsNullOrEmpty(text)) return text;
        // C:\Users\<name>\... -> C:\Users\<user>\...
        text = UserFolder().Replace(text, m => m.Groups[1].Value + "<user>");
        if (!string.IsNullOrWhiteSpace(userName) && userName.Length > 1)
            text = Regex.Replace(text, Regex.Escape(userName), "<user>", RegexOptions.IgnoreCase);
        if (!string.IsNullOrWhiteSpace(machineName) && machineName.Length > 1)
            text = Regex.Replace(text, Regex.Escape(machineName), "<pc>", RegexOptions.IgnoreCase);
        text = PrivateIpv4().Replace(text, "<local address>");
        text = MacAddress().Replace(text, "<hardware address>");
        return text;
    }

    [GeneratedRegex(@"([A-Za-z]:\\Users\\)[^\\\r\n]+", RegexOptions.IgnoreCase)]
    private static partial Regex UserFolder();

    // 10.x.x.x, 172.16-31.x.x, 192.168.x.x
    [GeneratedRegex(@"\b(?:10\.\d{1,3}|172\.(?:1[6-9]|2\d|3[01])|192\.168)\.\d{1,3}\.\d{1,3}\b")]
    private static partial Regex PrivateIpv4();

    [GeneratedRegex(@"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b")]
    private static partial Regex MacAddress();
}

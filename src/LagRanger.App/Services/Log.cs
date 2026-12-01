using System.IO;
using System.Text;
using LagRanger.Core;

namespace LagRanger.App.Services;

/// <summary>
/// Daily log files in the program's folder, kept for 7 days. Every line is cleaned of personal data first
/// (user name, PC name, home folder, local addresses). The log never leaves the PC unless the user ticks
/// "Add the log" in a bug report and sees the text before Send.
/// </summary>
public static class Log
{
    public const int KeepDays = 7;
    private static readonly object Gate = new();

    private static string TodayFile => Path.Combine(AppData.LogFolder, $"lagranger-{DateTime.Now:yyyy-MM-dd}.log");

    public static void Info(string area, string message) => Write("INFO", area, message);
    public static void Warn(string area, string message) => Write("WARN", area, message);
    public static void Error(string area, Exception ex) => Write("ERROR", area, ex.ToString());

    public static string Clean(string text) => LogText.Clean(text, Environment.UserName, Environment.MachineName);

    private static void Write(string level, string area, string message)
    {
        try
        {
            var line = $"{DateTime.Now:HH:mm:ss.fff} {level,-5} [{area}] {Clean(message)}{Environment.NewLine}";
            lock (Gate)
            {
                Directory.CreateDirectory(AppData.LogFolder);
                File.AppendAllText(TodayFile, line, Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A log must never stop the program.
        }
    }

    /// <summary>Deletes the program's own log files that are older than 7 days. Only files named lagranger-*.log.</summary>
    public static void CleanUpOldFiles()
    {
        try
        {
            if (!Directory.Exists(AppData.LogFolder)) return;
            var limit = DateTime.Now.Date.AddDays(-KeepDays);
            foreach (var file in Directory.EnumerateFiles(AppData.LogFolder, "lagranger-*.log"))
                if (File.GetLastWriteTime(file) < limit) File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The last lines of today's log (cleaned again), for a bug report.</summary>
    public static IReadOnlyList<string> LastLines(int count)
    {
        try
        {
            lock (Gate)
            {
                if (!File.Exists(TodayFile)) return Array.Empty<string>();
                return File.ReadAllLines(TodayFile).TakeLast(count).Select(Clean).ToList();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Array.Empty<string>(); }
    }
}

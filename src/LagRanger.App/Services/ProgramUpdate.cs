using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace LagRanger.App.Services;

/// <summary>A message for the user when Lag Ranger cannot update itself. Nothing was changed.</summary>
public sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The newest release on GitHub: version, download address, size and SHA-256 checksum.</summary>
public sealed record ProgramRelease(string Version, string DownloadUrl, long Size, string? Sha256, string? PageUrl);

/// <summary>
/// Self-update from the public GitHub Releases page (owner pick A). Only after the user's yes: download, SHA-256
/// check, swap the .exe, start the new copy. The new copy closes the old one (family rule 14). The request sends
/// nothing about the PC: only the program name and version in the User-Agent, as GitHub requires.
/// </summary>
public static class ProgramUpdate
{
    /// <summary>GitHub's number for the lag-ranger repository (the API also finds a repository by its number).</summary>
    public const long RepositoryId = 1478741785;
    public const string ExeName = "LagRanger.exe";
    public const string OldSuffix = ".old";
    public const string UpdatedArgument = "--updated";
    private const string TempSuffix = ".update";

    private static string ApiBase => $"https://api.github.com/repositories/{RepositoryId}";

    public static bool JustUpdated => Environment.GetCommandLineArgs().Contains(UpdatedArgument, StringComparer.OrdinalIgnoreCase);

    private static HttpClient NewClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("LagRanger/" + AppInfo.Version);
        return http;
    }

    /// <summary>The newest release, or null when there is none yet. Throws <see cref="UpdateException"/> when GitHub cannot be reached.</summary>
    public static async Task<ProgramRelease?> CheckAsync()
    {
        try
        {
            using var http = NewClient(TimeSpan.FromSeconds(15));
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var response = await http.GetAsync($"{ApiBase}/releases/latest");
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // no release yet
            if (!response.IsSuccessStatusCode) throw new UpdateException($"GitHub did not answer the update check (code {(int)response.StatusCode}). Try again later.");
            return Parse(await response.Content.ReadAsStringAsync());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new UpdateException("Lag Ranger could not reach GitHub. Check your internet connection and try again.", ex);
        }
    }

    public static ProgramRelease? Parse(string json)
    {
        try
        {
            return Core.ReleaseInfo.Parse(json, ExeName) is { } r ? new ProgramRelease(r.Version, r.DownloadUrl, r.Size, r.Sha256, r.PageUrl) : null;
        }
        catch (FormatException ex)
        {
            throw new UpdateException("GitHub sent a damaged answer. Try again later.", ex);
        }
    }

    public static bool IsNewer(ProgramRelease release) => Core.ReleaseInfo.IsNewer(release.Version, AppInfo.Version);

    /// <summary>Opens the release's download page (the address comes from GitHub's answer).</summary>
    public static void OpenReleasesPage(ProgramRelease? release)
    {
        if (release?.PageUrl is not { } url || !url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { Log.Warn("update", ex.Message); }
    }

    /// <summary>Downloads, checks and installs the release, then starts the new copy. On an error nothing is changed.</summary>
    public static async Task InstallAsync(ProgramRelease release, IProgress<double>? progress)
    {
        var exe = Environment.ProcessPath ?? throw new UpdateException("Lag Ranger cannot find its own file, so it cannot replace it.");
        var dir = Path.GetDirectoryName(exe)!;
        var sha = release.Sha256 ?? await ReadChecksumFileAsync(release);
        if (sha is null)
            throw new UpdateException("GitHub gave no checksum for this version, so Lag Ranger cannot check the download. It never installs a file that it cannot check.");
        if (!CanWrite(dir))
            throw new UpdateException($"Lag Ranger is in a folder that Windows protects ({dir}). Move LagRanger.exe to your Desktop or Documents and try again, or download the new version.");

        var temp = exe + TempSuffix;
        try { await DownloadAsync(temp, release, sha, progress); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException(ex is TaskCanceledException
                ? "The download took too long and stopped. Check your internet connection and try again."
                : "Lag Ranger could not download the new version. Check your internet connection and try again.", ex);
        }

        // Windows does not let a running program overwrite itself, but it can rename it.
        var old = exe + OldSuffix;
        try
        {
            TryDelete(old);
            File.Move(exe, old);
            try { File.Move(temp, exe); }
            catch { File.Move(old, exe); throw; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("Lag Ranger could not replace its file. Close other copies of Lag Ranger and try again, or download the new version.", ex);
        }
        Log.Info("update", $"Version {release.Version} installed; starting the new copy");
        Process.Start(new ProcessStartInfo(exe, UpdatedArgument) { UseShellExecute = true, WorkingDirectory = dir });
    }

    /// <summary>Fallback for releases without a GitHub digest: a "LagRanger.exe.sha256" file next to the program.</summary>
    private static async Task<string?> ReadChecksumFileAsync(ProgramRelease release)
    {
        try
        {
            using var http = NewClient(TimeSpan.FromSeconds(15));
            var text = await http.GetStringAsync(release.DownloadUrl + ".sha256");
            var hex = text.Trim().Split(' ', '\t')[0].ToLowerInvariant();
            return hex.Length == 64 && hex.All(Uri.IsHexDigit) ? hex : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return null; }
    }

    private static async Task DownloadAsync(string temp, ProgramRelease release, string sha256, IProgress<double>? progress)
    {
        using var http = NewClient(TimeSpan.FromMinutes(15));
        using var response = await http.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
            throw new UpdateException("GitHub has no download for this version yet. Try again later, or use the download page.");
        var total = response.Content.Headers.ContentLength ?? release.Size;
        await using (var input = await response.Content.ReadAsStreamAsync())
        await using (var output = File.Create(temp))
        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            var buffer = new byte[81920];
            long done = 0;
            int read;
            while ((read = await input.ReadAsync(buffer)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read));
                hash.AppendData(buffer, 0, read);
                done += read;
                if (total > 0) progress?.Report(Math.Min(1.0, done / (double)total));
            }
            if (Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant() != sha256)
            {
                output.Close();
                TryDelete(temp);
                throw new UpdateException("The download did not pass the check (wrong checksum). Lag Ranger deleted it and changed nothing.");
            }
        }
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            using (File.Create(Path.Combine(dir, ".lagranger-write-test"), 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>In the new copy after an update: close the old copy (family rule 14), then remove the update's own files.</summary>
    public static void CleanUpAfterUpdate()
    {
        if (Environment.ProcessPath is not { } exe) return;
        _ = Task.Run(async () =>
        {
            CloseOldCopy(exe + OldSuffix);
            for (var i = 0; i < 10 && (File.Exists(exe + OldSuffix) || File.Exists(exe + TempSuffix)); i++)
            {
                TryDelete(exe + OldSuffix);
                TryDelete(exe + TempSuffix);
                await Task.Delay(1000);
            }
        });
    }

    private static void CloseOldCopy(string oldExe)
    {
        var me = Environment.ProcessId;
        // A renamed program keeps its process name, so the old copy has the same name as this one.
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Environment.ProcessPath!)))
        {
            using (p)
            {
                try
                {
                    if (p.Id == me || !string.Equals(p.MainModule?.FileName, oldExe, StringComparison.OrdinalIgnoreCase)) continue;
                    Log.Info("update", "Closing the old version after the update");
                    p.CloseMainWindow();
                    if (!p.WaitForExit(4000)) p.Kill();
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    Log.Warn("update", "Could not close the old version: " + ex.Message);
                }
            }
        }
    }
}

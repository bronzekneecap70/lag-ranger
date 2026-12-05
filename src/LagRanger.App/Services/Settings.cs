using System.IO;
using System.Text.Json;

namespace LagRanger.App.Services;

public enum ThemeChoice { Windows, Dark, Light }

/// <summary>The user's choices, saved in settings.json in the program's folder.</summary>
public sealed class Settings
{
    public ThemeChoice Theme { get; set; } = ThemeChoice.Windows;
    public bool HolidayCostumes { get; set; } = true;
    /// <summary>The user allowed internet checks (pings to public servers and the speed test).</summary>
    public bool Online { get; set; }
    /// <summary>The parts of Run Check the user ticked.</summary>
    public bool PingTest { get; set; } = true;
    public bool DownloadTest { get; set; } = true;
    public bool UploadTest { get; set; } = true;
    /// <summary>The version that ran last, for the "What's New" pop-up after an update.</summary>
    public string? LastVersion { get; set; }

    /// <summary>True when settings.json was there at start (Lag Ranger ran on this PC before).</summary>
    public static bool FileExisted { get; private set; }

    private static string FilePath => Path.Combine(AppData.Folder, "settings.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static Settings Current { get; private set; } = Load();

    /// <summary>Screenshot runs use fresh settings and never save them.</summary>
    public static bool ReadOnly { get; set; }

    public static void UseDefaults() => Current = new Settings();

    public static void Save()
    {
        if (ReadOnly) return;
        try
        {
            Directory.CreateDirectory(AppData.Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("settings", "Could not save settings: " + ex.Message);
        }
    }

    private static Settings Load()
    {
        try
        {
            FileExisted = File.Exists(FilePath);
            return FileExisted ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new() : new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Settings();
        }
    }
}

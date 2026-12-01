using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using LagRanger.Core;

namespace LagRanger.App.Services;

/// <summary>
/// The last 20 checks, saved on this PC only (history.json in the program's folder). Only times and numbers.
/// Screenshot and self-test runs keep the list in memory and never save it.
/// </summary>
public static class PastChecks
{
    private static string FilePath => Path.Combine(AppData.Folder, "history.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static IReadOnlyList<PastCheck> List { get; private set; } = Load();

    public static event Action? Changed;

    public static void Add(CheckResult result)
    {
        List = CheckHistory.Add(List, PastCheck.From(result, DateTime.Now));
        Save();
        Changed?.Invoke();
    }

    /// <summary>Screenshot run: a fixed sample list.</summary>
    public static void Use(IReadOnlyList<PastCheck> list)
    {
        List = list;
        Changed?.Invoke();
    }

    public static void Clear()
    {
        List = Array.Empty<PastCheck>();
        Save();
        Log.Info("history", "Past checks cleared by the user");
        Changed?.Invoke();
    }

    private static void Save()
    {
        if (Settings.ReadOnly) return;
        try
        {
            Directory.CreateDirectory(AppData.Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(List, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("history", "Could not save past checks: " + ex.Message);
        }
    }

    private static IReadOnlyList<PastCheck> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return Array.Empty<PastCheck>();
            var list = JsonSerializer.Deserialize<List<PastCheck>>(File.ReadAllText(FilePath), Options) ?? new();
            return list.OrderByDescending(c => c.Time).Take(CheckHistory.Max).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            Log.Warn("history", "Could not read past checks: " + ex.Message);
            return Array.Empty<PastCheck>();
        }
    }
}

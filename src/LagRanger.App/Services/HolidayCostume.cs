using LagRanger.Core;

namespace LagRanger.App.Services;

/// <summary>Nigel's costume today, from the PC clock only. "--holiday=name" forces one (preview and screenshots).</summary>
public static class HolidayCostume
{
    private static Holiday? _forced;

    public static event Action? Changed;

    public static void Start(IEnumerable<string> args)
    {
        foreach (var arg in args)
            if (arg.StartsWith("--holiday=", StringComparison.OrdinalIgnoreCase))
                _forced = Holidays.Parse(arg["--holiday=".Length..]);
    }

    /// <summary>Screenshot run: show one costume.</summary>
    public static void Force(Holiday? holiday)
    {
        _forced = holiday;
        Changed?.Invoke();
    }

    public static Holiday Current =>
        _forced ?? (Settings.Current.HolidayCostumes ? Holidays.Active(DateOnly.FromDateTime(DateTime.Now)) : Holiday.None);

    public static void SetEnabled(bool on)
    {
        Settings.Current.HolidayCostumes = on;
        Settings.Save();
        Changed?.Invoke();
    }

    /// <summary>The art frame name for Nigel today, for example "nigel_halloween".</summary>
    public static string Frame(bool blink)
    {
        var h = Current;
        var name = h == Holiday.None ? "nigel" : "nigel_" + Holidays.Key(h);
        return blink ? name + "_blink" : name;
    }
}

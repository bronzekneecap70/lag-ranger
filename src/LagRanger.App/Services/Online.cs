namespace LagRanger.App.Services;

/// <summary>
/// The Online/Offline switch (family tie). Offline: Lag Ranger talks only to your own router. Online (after the
/// user agrees): it also pings two large public servers and runs the speed test. The choice is saved.
/// </summary>
public static class Online
{
    public static event Action? Changed;

    public static bool IsOn => Settings.Current.Online;

    public static void Set(bool on)
    {
        if (Settings.Current.Online == on) return;
        Settings.Current.Online = on;
        Settings.Save();
        Log.Info("online", on ? "User went online" : "User went offline");
        Changed?.Invoke();
    }
}

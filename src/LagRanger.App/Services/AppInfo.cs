using System.Reflection;

namespace LagRanger.App.Services;

public static class AppInfo
{
    public static string Version { get; } = ReadVersion();

    public static string Windows => $"Windows {Environment.OSVersion.Version}";

    private static string ReadVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }
}

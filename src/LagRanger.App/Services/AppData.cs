using System.IO;

namespace LagRanger.App.Services;

/// <summary>The program's own folder: %LOCALAPPDATA%\LagRanger (settings and logs). Nothing else is written.</summary>
public static class AppData
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LagRanger");

    public static string LogFolder => Path.Combine(Folder, "logs");
}

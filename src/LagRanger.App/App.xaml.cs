using System.IO;
using System.Windows;
using System.Windows.Threading;
using LagRanger.App.Services;

namespace LagRanger.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Layout check for test builds: "LagRanger.exe --screenshots <folder>" saves every page at three window
        // sizes in both themes, then closes. It uses fresh settings and saves nothing else.
        var shots = Array.IndexOf(e.Args, "--screenshots");
        if (shots >= 0 && shots + 1 < e.Args.Length)
        {
            global::LagRanger.App.MainWindow.ScreenshotFolder = Path.GetFullPath(e.Args[shots + 1]);
            Settings.UseDefaults();
            Settings.ReadOnly = true;
        }

        // Test run on a real PC (family rule 17): "LagRanger.exe --self-test <folder>". Offline, no admin,
        // no questions; it saves pictures and self-test.txt, then closes.
        var selfTest = Array.IndexOf(e.Args, "--self-test");
        if (selfTest >= 0 && selfTest + 1 < e.Args.Length)
        {
            global::LagRanger.App.MainWindow.SelfTestFolder = Path.GetFullPath(e.Args[selfTest + 1]);
            Settings.UseDefaults();
            Settings.ReadOnly = true;
        }

        // "Measure Each App" helper: started by Lag Ranger itself with admin rights. No window; measures, writes
        // the file, closes. Lag Ranger's normal window never runs with admin.
        var measure = Array.IndexOf(e.Args, "--measure-apps");
        if (measure >= 0 && measure + 2 < e.Args.Length && int.TryParse(e.Args[measure + 1], out var seconds))
        {
            Log.Info("app", $"Measure helper start, version {AppInfo.Version}");
            Shutdown(Network.AppMeter.RunHelper(seconds, Path.GetFullPath(e.Args[measure + 2])));
            return;
        }

        // Build machine check of the speed test: "LagRanger.exe --speed-test". No window; logs both speeds, exit 0 when both work.
        if (Array.IndexOf(e.Args, "--speed-test") >= 0)
        {
            var result = Task.Run(() => Network.CheckRunner.RunAsync(true, new Network.CheckParts(true, true, true),
                new Progress<Network.CheckProgress>(), default)).GetAwaiter().GetResult();
            var (down, up) = (result.DownloadMbps, result.UploadMbps);
            Console.WriteLine($"Download {down?.ToString("0") ?? "-"} Mbps, upload {up?.ToString("0") ?? "-"} Mbps, load +{result.LoadLagMs?.ToString("0") ?? "-"} ms");
            Shutdown(down > 0 && up > 0 ? 0 : 3);
            return;
        }

        // Build machine check of Game Server Ping: exit 0 only when every region answers.
        if (Array.IndexOf(e.Args, "--server-ping") >= 0)
        {
            var results = Task.Run(() => Network.ServerPinger.RunAsync(Core.GameServers.All, null, default)).GetAwaiter().GetResult();
            foreach (var r in results) Log.Info("servers", $"{r.Region.Id}: {r.Ms?.ToString("0") ?? "no answer"} ms");
            Shutdown(results.All(r => r.Ms is not null) ? 0 : 4);
            return;
        }

        Log.CleanUpOldFiles();
        Log.Info("app", $"Start, version {AppInfo.Version}, {AppInfo.Windows}, {(Environment.Is64BitProcess ? "64" : "32")}-bit");
        Exit += (_, args) => Log.Info("app", $"Close, code {args.ApplicationExitCode}");

        Theme.Start();                // light or dark before the first window opens
        HolidayCostume.Start(e.Args); // Nigel's costume (PC clock only)

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var root = e.Exception;
        while (root.InnerException is not null) root = root.InnerException;
        var window = Current?.MainWindow;
        var fatal = window is null || !window.IsLoaded;
        var code = $"LR-{Math.Abs(StableHash(root.GetType().Name + root.TargetSite?.Name)) % 10000:0000}";
        Log.Warn("app", $"Error {code}{(fatal ? " at start, program closes" : "")}");
        Log.Error("app", e.Exception);
        e.Handled = true;
        if (global::LagRanger.App.MainWindow.ScreenshotFolder is not null || global::LagRanger.App.MainWindow.SelfTestFolder is not null)
        {
            Current?.Shutdown(2); // build machine or unattended test run: no dialog that waits for a click
            return;
        }
        var message = $"Error code: {code}\n\n{root.GetType().Name}: {Log.Clean(root.Message)}\n\n" +
                      "Nothing on your PC was changed. To tell us about it, open the gear menu and click Report a Bug." +
                      (fatal ? "\n\nLag Ranger will now close. Please start it again." : "");
        try { LagDialog.Info(window, "Something went wrong", message); }
        catch { MessageBox.Show(message, "Lag Ranger", MessageBoxButton.OK, MessageBoxImage.Warning); }
        if (fatal) Current?.Shutdown(1);
    }

    /// <summary>The same short code for the same error on every PC (string.GetHashCode changes per run).</summary>
    private static int StableHash(string text)
    {
        unchecked
        {
            var h = 23;
            foreach (var c in text) h = h * 31 + c;
            return h;
        }
    }
}

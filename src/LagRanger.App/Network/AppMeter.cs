using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>
/// "Measure Each App" (owner pick 1B): how much each program downloads and uploads, for a few seconds.
/// Windows tells this only to programs with admin rights, through its own event tracing (the TCP/IP and UDP
/// send/receive events of the kernel). So the normal Lag Ranger (no admin) starts a second copy of itself with
/// "--measure-apps &lt;seconds&gt; &lt;file&gt;" and admin rights. That copy has no window: it counts bytes per
/// program, writes the totals (program name and bytes per second, nothing else) to the file and closes.
/// It reads only sizes and process numbers, never the data itself, and changes nothing.
/// </summary>
public static class AppMeter
{
    public const int Seconds = 10;

    // Classic kernel event classes and their send/receive opcodes (IPv4 10/11, IPv6 26/27).
    private static readonly Guid TcpIp = new("9a280ac0-c8e0-11d1-84e2-00c04fb998a2");
    private static readonly Guid UdpIp = new("bf3a50c5-a9c9-4988-a005-2df0b7c80f80");

    private const string SessionName = "LagRanger-MeasureApps";
    private const uint WnodeFlagTracedGuid = 0x00020000;
    private const uint RealTimeMode = 0x00000100;
    private const uint SystemLoggerMode = 0x02000000;
    private const uint FlagNetworkTcpIp = 0x00010000;
    private const uint ControlStop = 1;
    private const int ErrorAlreadyExists = 183;
    private const uint ProcessTraceModeRealTime = 0x00000100;
    private const uint ProcessTraceModeEventRecord = 0x10000000;
    private const int PropertiesSize = 120;   // EVENT_TRACE_PROPERTIES on 64-bit Windows
    private const int NameSpace = 1024;

    /// <summary>The result file name that the normal Lag Ranger makes: <c>measure-&lt;32 hex&gt;.json</c> in its own folder.</summary>
    public static string NewResultFile() => Path.Combine(AppData.Folder, $"measure-{Guid.NewGuid():N}.json");

    /// <summary>Elevated helper: measures, writes the file, returns the exit code (0 = OK).</summary>
    /// <remarks>
    /// The helper has admin rights, but the folder is the user's own, so any program of the user can change it.
    /// The helper therefore writes only to a NEW file with a name that <see cref="NewResultFile"/> makes, and only
    /// when no folder on the way is a link to another place. Anything else: it measures nothing and stops.
    /// </remarks>
    public static int RunHelper(int seconds, string file)
    {
        if (!IsOwnResultFile(file))
        {
            Log.Warn("measure", "Refused a result file outside Lag Ranger's folder");
            return 5;
        }
        try
        {
            seconds = Math.Clamp(seconds, 3, 30); // the speeds are per second of the real measure time
            var totals = Measure(TimeSpan.FromSeconds(seconds));
            var list = totals
                .Select(p => new AppMeasure(AppConnections.NameOf(p.Key), p.Value.Down / (double)seconds, p.Value.Up / (double)seconds))
                .GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase) // one line per program (a browser has many processes)
                .Select(g => new AppMeasure(g.Key, g.Sum(m => m.DownBytesPerSecond), g.Sum(m => m.UpBytesPerSecond)))
                .ToList();
            WriteNew(file, JsonSerializer.Serialize(list));
            Log.Info("measure", $"Measured {list.Count} programs for {seconds} s; events: " +
                                string.Join(", ", Seen.OrderByDescending(s => s.Value).Take(12).Select(s => $"{s.Key}={s.Value}")));
            return 0;
        }
        catch (Exception ex)
        {
            Log.Error("measure", ex);
            try { WriteNew(file, JsonSerializer.Serialize(new { error = ex.Message })); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return 4;
        }
    }

    private static bool IsOwnResultFile(string file)
    {
        try
        {
            var full = Path.GetFullPath(file);
            var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppData.Folder));
            if (!string.Equals(Path.GetDirectoryName(full), folder, StringComparison.OrdinalIgnoreCase)) return false;
            var name = Path.GetFileName(full);
            if (name.Length != "measure-".Length + 32 + ".json".Length || !name.StartsWith("measure-", StringComparison.Ordinal)
                || !name.EndsWith(".json", StringComparison.Ordinal)
                || !name.AsSpan("measure-".Length, 32).ToString().All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'))
                return false;
            for (var dir = new DirectoryInfo(folder); dir is not null; dir = dir.Parent)
                if (!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException or System.Security.SecurityException)
        {
            return false;
        }
    }

    /// <summary>Writes a NEW file. Fails when something is already at that name (also a link).</summary>
    private static void WriteNew(string file, string text)
    {
        using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream);
        writer.Write(text);
    }

    /// <summary>Reads the helper's file. Null when the file has no list (the helper failed).</summary>
    public static IReadOnlyList<AppMeasure>? ReadResult(string file)
    {
        try
        {
            var text = File.ReadAllText(file);
            return text.TrimStart().StartsWith('[') ? JsonSerializer.Deserialize<List<AppMeasure>>(text) : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Bytes received and sent per process id during the time. Needs admin rights.</summary>
    public static Dictionary<int, (long Down, long Up)> Measure(TimeSpan time)
    {
        if (!Environment.Is64BitProcess) throw new PlatformNotSupportedException("64-bit Windows only.");
        var totals = new Dictionary<int, (long Down, long Up)>();
        var properties = NewProperties();
        IntPtr loggerName = IntPtr.Zero;
        ulong session = 0, trace = ulong.MaxValue;
        try
        {
            var status = StartTraceW(out session, SessionName, properties);
            if (status == ErrorAlreadyExists)
            {
                // Our own session from a run that did not close. It has our name, so it is ours to stop.
                ControlTraceW(0, SessionName, NewPropertiesInto(properties), ControlStop);
                status = StartTraceW(out session, SessionName, NewPropertiesInto(properties));
            }
            if (status != 0) throw new InvalidOperationException($"Windows did not start the measure (error {status}).");

            EventRecordCallback callback = record => OnEvent(record, totals);
            var logfile = Marshal.AllocHGlobal(LogFileSize);
            loggerName = Marshal.StringToHGlobalUni(SessionName);
            try
            {
                for (var i = 0; i < LogFileSize; i++) Marshal.WriteByte(logfile, i, 0);
                Marshal.WriteIntPtr(logfile, 8, loggerName);                                   // LoggerName
                Marshal.WriteInt32(logfile, 28, unchecked((int)(ProcessTraceModeRealTime | ProcessTraceModeEventRecord)));
                Marshal.WriteIntPtr(logfile, 424, Marshal.GetFunctionPointerForDelegate(callback)); // EventRecordCallback
                trace = OpenTraceW(logfile);
                if (trace == ulong.MaxValue) throw new InvalidOperationException($"Windows did not open the measure (error {Marshal.GetLastWin32Error()}).");

                var reader = new Thread(() => ProcessTrace(new[] { trace }, 1, IntPtr.Zero, IntPtr.Zero)) { IsBackground = true };
                reader.Start();
                // Read the program names while the programs still run (a short download can end before the measure).
                var end = DateTime.UtcNow + time;
                while (DateTime.UtcNow < end)
                {
                    Thread.Sleep(500);
                    int[] pids;
                    lock (totals) pids = totals.Keys.ToArray();
                    foreach (var pid in pids.Where(p => p > 4)) AppConnections.NameOf(pid);
                }
                ControlTraceW(session, null, NewPropertiesInto(properties), ControlStop);
                session = 0;
                reader.Join(TimeSpan.FromSeconds(5));
                GC.KeepAlive(callback);
            }
            finally
            {
                Marshal.FreeHGlobal(logfile);
            }
        }
        finally
        {
            if (trace != ulong.MaxValue) CloseTrace(trace);
            if (session != 0) ControlTraceW(session, null, NewPropertiesInto(properties), ControlStop);
            if (loggerName != IntPtr.Zero) Marshal.FreeHGlobal(loggerName);
            Marshal.FreeHGlobal(properties);
        }
        lock (totals) return totals.Where(t => t.Key > 4).ToDictionary(t => t.Key, t => t.Value);
    }

    /// <summary>Event counts per class and opcode, for the log (helps when a measure looks wrong).</summary>
    private static readonly Dictionary<string, int> Seen = new();

    private const int LogFileSize = 448; // EVENT_TRACE_LOGFILEW on 64-bit Windows

    private static void OnEvent(IntPtr record, Dictionary<int, (long Down, long Up)> totals)
    {
        // EVENT_RECORD: EventHeader.ProviderId at 24, EventDescriptor.Opcode at 45, UserDataLength at 86, UserData at 96.
        var provider = Marshal.PtrToStructure<Guid>(record + 24);
        var opcode = Marshal.ReadByte(record, 45);
        lock (Seen)
        {
            var key = $"{(provider == TcpIp ? "TcpIp" : provider == UdpIp ? "UdpIp" : provider.ToString()[..8])}/{opcode}";
            Seen[key] = Seen.GetValueOrDefault(key) + 1;
        }
        if (provider != TcpIp && provider != UdpIp) return;
        var send = opcode is 10 or 26;
        var receive = opcode is 11 or 27;
        if (!send && !receive) return;
        var length = (ushort)Marshal.ReadInt16(record, 86);
        var data = Marshal.ReadIntPtr(record, 96);
        if (length < 12 || data == IntPtr.Zero) return;
        // Payload starts with PID (uint32), size (uint32), then the remote address (IPv4: 4 bytes, IPv6: 16).
        var pid = Marshal.ReadInt32(data, 0);
        var size = (uint)Marshal.ReadInt32(data, 4);
        if (opcode is 10 or 11 && Marshal.ReadByte(data, 8) == 127) return; // loopback, not internet
        lock (totals)
        {
            var (down, up) = totals.GetValueOrDefault(pid);
            totals[pid] = send ? (down, up + size) : (down + size, up);
        }
    }

    private static IntPtr NewProperties() => NewPropertiesInto(Marshal.AllocHGlobal(PropertiesSize + NameSpace));

    /// <summary>Fills EVENT_TRACE_PROPERTIES: a private real-time system logger with the TCP/IP events only.</summary>
    private static IntPtr NewPropertiesInto(IntPtr p)
    {
        for (var i = 0; i < PropertiesSize + NameSpace; i++) Marshal.WriteByte(p, i, 0);
        Marshal.WriteInt32(p, 0, PropertiesSize + NameSpace);              // Wnode.BufferSize
        Marshal.StructureToPtr(Guid.NewGuid(), p + 24, false);             // Wnode.Guid
        Marshal.WriteInt32(p, 40, 1);                                      // Wnode.ClientContext: QPC clock
        Marshal.WriteInt32(p, 44, unchecked((int)WnodeFlagTracedGuid));    // Wnode.Flags
        Marshal.WriteInt32(p, 48, 64);                                     // BufferSize (KB)
        Marshal.WriteInt32(p, 64, unchecked((int)(RealTimeMode | SystemLoggerMode))); // LogFileMode
        Marshal.WriteInt32(p, 68, 1);                                      // FlushTimer (s)
        Marshal.WriteInt32(p, 72, unchecked((int)FlagNetworkTcpIp));       // EnableFlags
        Marshal.WriteInt32(p, 116, PropertiesSize);                        // LoggerNameOffset
        return p;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void EventRecordCallback(IntPtr record);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int StartTraceW(out ulong handle, string name, IntPtr properties);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int ControlTraceW(ulong handle, string? name, IntPtr properties, uint control);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern ulong OpenTraceW(IntPtr logfile);

    [DllImport("advapi32.dll")]
    private static extern int ProcessTrace(ulong[] handles, uint count, IntPtr start, IntPtr end);

    [DllImport("advapi32.dll")]
    private static extern int CloseTrace(ulong handle);
}

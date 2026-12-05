using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>
/// Which programs have open internet connections now (the Windows connection table, the same list "netstat -b"
/// shows) and the total traffic of the adapter. Read only, no admin rights. Connections to the own PC or the
/// home network do not count.
/// </summary>
public static class AppConnections
{
    public static IReadOnlyList<AppUse> Read()
    {
        var perPid = new Dictionary<int, int>();
        Count(NativeMethods.AfInet, perPid);
        Count(NativeMethods.AfInet6, perPid);
        // Windows gives a closed program's number to a new program later: forget the names of numbers that are gone.
        foreach (var pid in Names.Keys.Where(p => !perPid.ContainsKey(p)).ToList()) Names.Remove(pid);
        var rows = perPid.Select(p => new AppUse(NameOf(p.Key), p.Value, null)).ToList();
        return AppTraffic.Merge(rows);
    }

    private static void Count(int family, Dictionary<int, int> perPid)
    {
        var size = 0;
        NativeMethods.GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, NativeMethods.TcpTableOwnerPidAll, 0);
        if (size <= 0) return;
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (NativeMethods.GetExtendedTcpTable(buffer, ref size, false, family, NativeMethods.TcpTableOwnerPidAll, 0) != 0) return;
            var rows = Marshal.ReadInt32(buffer);
            // MIB_TCPROW_OWNER_PID: 24 bytes. MIB_TCP6ROW_OWNER_PID: 56 bytes.
            var rowSize = family == NativeMethods.AfInet ? 24 : 56;
            for (var i = 0; i < rows; i++)
            {
                var row = buffer + 4 + i * rowSize;
                int state, pid;
                IPAddress remote;
                if (family == NativeMethods.AfInet)
                {
                    state = Marshal.ReadInt32(row, 0);
                    remote = new IPAddress((uint)Marshal.ReadInt32(row, 12));
                    pid = Marshal.ReadInt32(row, 20);
                }
                else
                {
                    var bytes = new byte[16];
                    Marshal.Copy(row + 24, bytes, 0, 16);
                    remote = new IPAddress(bytes);
                    state = Marshal.ReadInt32(row, 48);
                    pid = Marshal.ReadInt32(row, 52);
                }
                if (state != NativeMethods.MibTcpStateEstablished || pid <= 4 || !IsInternet(remote)) continue;
                perPid[pid] = perPid.GetValueOrDefault(pid) + 1;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static bool IsInternet(IPAddress a)
    {
        if (IPAddress.IsLoopback(a)) return false;
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        if (a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            return !(a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || a.IsIPv6UniqueLocal || a.Equals(IPAddress.IPv6None));
        var b = a.GetAddressBytes();
        return !(b[0] == 10 || b[0] == 0 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168)
                 || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] is >= 64 and <= 127));
    }

    private static readonly Dictionary<int, string> Names = new();

    /// <summary>The program's name as Windows shows it (file description), else the process name.</summary>
    internal static string NameOf(int pid)
    {
        if (Names.TryGetValue(pid, out var cached)) return cached;
        string name;
        try
        {
            using var process = Process.GetProcessById(pid);
            name = process.ProcessName;
            try
            {
                var description = process.MainModule?.FileVersionInfo.FileDescription;
                if (!string.IsNullOrWhiteSpace(description) && description.Length <= 40) name = description.Trim();
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // A Windows service or a program with admin rights: only the process name is readable.
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return "A program that just closed"; // not kept: the number can belong to a new program soon
        }
        return Names[pid] = name;
    }

    /// <summary>The adapter's received and sent byte counters (for the total speed).</summary>
    public static (long Received, long Sent)? Counters(NetworkInterface? adapter)
    {
        if (adapter is null) return null;
        try
        {
            var s = adapter.GetIPStatistics();
            return (s.BytesReceived, s.BytesSent);
        }
        catch (NetworkInformationException ex)
        {
            Log.Warn("apps", "No adapter counters: " + ex.Message);
            return null;
        }
    }
}

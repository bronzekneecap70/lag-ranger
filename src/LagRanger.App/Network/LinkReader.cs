using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using LagRanger.App.Services;
using LagRanger.Core;

namespace LagRanger.App.Network;

/// <summary>The network adapter Windows uses for the internet, and its router address. Read only.</summary>
public sealed record ActiveLink(LinkInfo Info, IPAddress? Router, NetworkInterface? Adapter);

public static class LinkReader
{
    public static ActiveLink Read()
    {
        var adapter = FindInternetAdapter();
        if (adapter is null) return new ActiveLink(LinkInfo.NotConnected, null, null);

        var kind = adapter.NetworkInterfaceType switch
        {
            NetworkInterfaceType.Wireless80211 => LinkKind.WiFi,
            NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT
                or NetworkInterfaceType.FastEthernetFx or NetworkInterfaceType.Ethernet3Megabit => LinkKind.Cable,
            _ => LinkKind.Other,
        };
        double? linkMbps = adapter.Speed > 0 ? adapter.Speed / 1_000_000.0 : null;
        int? signal = kind == LinkKind.WiFi ? WiFiSignal(adapter.Id) : null;
        var router = adapter.GetIPProperties().GatewayAddresses
            .Select(g => g.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
        Log.Info("link", $"{kind}, link {linkMbps?.ToString("0") ?? "?"} Mbps, signal {signal?.ToString() ?? "-"}, router {(router is null ? "none" : "found")}");
        return new ActiveLink(new LinkInfo(kind, adapter.Description, linkMbps, signal, null), router, adapter);
    }

    private static NetworkInterface? FindInternetAdapter()
    {
        var all = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                        && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .ToList();

        // Ask Windows which adapter it would use for a public address. Nothing is sent for this.
        try
        {
            var target = BitConverter.ToUInt32(IPAddress.Parse("1.1.1.1").GetAddressBytes(), 0);
            if (NativeMethods.GetBestInterface(target, out var index) == 0)
            {
                var best = all.FirstOrDefault(n => n.Supports(NetworkInterfaceComponent.IPv4)
                                                   && n.GetIPProperties().GetIPv4Properties()?.Index == index);
                if (best is not null) return best;
            }
        }
        catch (Exception ex) when (ex is NetworkInformationException or DllNotFoundException or EntryPointNotFoundException)
        {
            Log.Warn("link", "Best interface not known: " + ex.Message);
        }

        // Fallback: an adapter with a router address; cable before Wi-Fi.
        return all
            .Where(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 1 : 0)
            .FirstOrDefault();
    }

    /// <summary>The Wi-Fi signal quality (0-100) from the Native Wifi API. Null when Windows does not share it.</summary>
    private static int? WiFiSignal(string adapterId)
    {
        if (!Guid.TryParse(adapterId, out var id)) return null;
        var handle = IntPtr.Zero;
        try
        {
            if (NativeMethods.WlanOpenHandle(2, IntPtr.Zero, out _, out handle) != 0) return null;
            var status = NativeMethods.WlanQueryInterface(handle, id, NativeMethods.WlanIntfOpcodeCurrentConnection, IntPtr.Zero,
                out var size, out var data, IntPtr.Zero);
            if (status != 0)
            {
                // Newer Windows versions share Wi-Fi details only when location access is allowed for apps.
                Log.Info("link", $"Wi-Fi details not shared by Windows (code {status})");
                return null;
            }
            try
            {
                // WLAN_CONNECTION_ATTRIBUTES: the signal quality (ULONG) is at byte 576.
                const int signalOffset = 576;
                return size >= signalOffset + 4 ? Math.Clamp(Marshal.ReadInt32(data, signalOffset), 0, 100) : null;
            }
            finally
            {
                NativeMethods.WlanFreeMemory(data);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null; // no Wi-Fi service on this PC
        }
        finally
        {
            if (handle != IntPtr.Zero) NativeMethods.WlanCloseHandle(handle, IntPtr.Zero);
        }
    }
}

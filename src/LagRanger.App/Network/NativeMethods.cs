using System.Runtime.InteropServices;

namespace LagRanger.App.Network;

/// <summary>Windows network functions. All of them only read, and none needs admin rights.</summary>
internal static partial class NativeMethods
{
    public const int AfInet = 2;
    public const int AfInet6 = 23;
    public const int TcpTableOwnerPidAll = 5;
    public const int MibTcpStateEstablished = 5;
    public const int ErrorInsufficientBuffer = 122;

    [LibraryImport("iphlpapi.dll")]
    public static partial int GetExtendedTcpTable(IntPtr table, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order,
        int addressFamily, int tableClass, int reserved);

    /// <summary>The interface Windows uses to reach an address (computed locally, nothing is sent).</summary>
    [LibraryImport("iphlpapi.dll")]
    public static partial int GetBestInterface(uint destination, out uint index);

    // ---- Wi-Fi (Native Wifi API) ----
    public const int WlanIntfOpcodeCurrentConnection = 7;

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negotiatedVersion, out IntPtr handle);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanCloseHandle(IntPtr handle, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

    [LibraryImport("wlanapi.dll")]
    public static partial int WlanQueryInterface(IntPtr handle, in Guid interfaceGuid, int opcode, IntPtr reserved,
        out int dataSize, out IntPtr data, IntPtr opcodeValueType);

    [LibraryImport("wlanapi.dll")]
    public static partial void WlanFreeMemory(IntPtr memory);
}

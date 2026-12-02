namespace SnmpDeviceMonitor.Core;

/// <summary>ifAdminStatus / ifOperStatus values from IF-MIB.</summary>
public enum InterfaceStatus
{
    Up = 1,
    Down = 2,
    Testing = 3,
    Unknown = 4,
    Dormant = 5,
    NotPresent = 6,
    LowerLayerDown = 7,
}

/// <summary>One row of the device's interface table.</summary>
/// <param name="AdminStatus">What the operator configured (port enabled or disabled).</param>
/// <param name="OperStatus">What is actually happening (link up or down).</param>
/// <param name="InOctets">Total bytes received since the counter started. Only its change over time is meaningful.</param>
public sealed record InterfaceInfo(
    int Index,
    string Name,
    string Description,
    int Type,
    int Mtu,
    string MacAddress,
    InterfaceStatus AdminStatus,
    InterfaceStatus OperStatus,
    long SpeedMbps,
    ulong InOctets,
    ulong OutOctets,
    long InErrors,
    long OutErrors);
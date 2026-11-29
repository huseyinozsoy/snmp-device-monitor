using System.Net;

namespace SnmpDeviceMonitor.Core;

/// <summary>A device we talk to over SNMP v2c.</summary>
public sealed record SnmpDevice(string Name, IPEndPoint Endpoint, string Community = "public");

/// <summary>Values from the device's MIB-II system group.</summary>
public sealed record SystemInfo(
    string Name,
    string Description,
    string Location,
    string Contact,
    TimeSpan Uptime);

/// <summary>
/// The device did not answer in time. With SNMP v1/v2c a wrong community string
/// looks exactly like this: the agent stays silent instead of returning an error.
/// </summary>
public sealed class SnmpTimeoutException(SnmpDevice device, TimeSpan timeout)
    : Exception($"No response from {device.Name} ({device.Endpoint}) within {timeout.TotalMilliseconds:0} ms. " +
                "The device may be down, or the community string may be wrong.")
{
    public SnmpDevice Device { get; } = device;
}
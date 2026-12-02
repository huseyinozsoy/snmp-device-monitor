using System.Net;
using Microsoft.Extensions.Options;
using SnmpDeviceMonitor.Core;

namespace SnmpDeviceMonitor.Api;

/// <summary>The "Snmp" section of appsettings.json.</summary>
public sealed class SnmpOptions
{
    public const string SectionName = "Snmp";

    public int TimeoutMs { get; set; } = 2000;

    public List<DeviceOptions> Devices { get; set; } = [];
}

public sealed class DeviceOptions
{
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 161;
    public string Community { get; set; } = "public";
}

/// <summary>What the API shows about a device. The community string is a secret, so it stays out.</summary>
public sealed record DeviceSummary(string Name, string Host, int Port);

/// <summary>The configured devices, looked up by name (case-insensitive).</summary>
public sealed class DeviceRegistry(IOptions<SnmpOptions> options)
{
    private readonly Dictionary<string, SnmpDevice> _devices = options.Value.Devices.ToDictionary(
        d => d.Name,
        d => new SnmpDevice(d.Name, new IPEndPoint(IPAddress.Parse(d.Host), d.Port), d.Community),
        StringComparer.OrdinalIgnoreCase);

    public IEnumerable<SnmpDevice> All => _devices.Values;

    public SnmpDevice? Find(string name) => _devices.GetValueOrDefault(name);
}
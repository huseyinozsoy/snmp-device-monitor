using Lextm.SharpSnmpLib;

namespace SnmpDeviceMonitor.Core;

/// <summary>Turns raw SNMP values into domain models.</summary>
public sealed class DeviceReader(ISnmpClient snmp)
{
    private static readonly ObjectIdentifier[] SystemOids =
        [Oids.SysName, Oids.SysDescr, Oids.SysLocation, Oids.SysContact, Oids.SysUpTime];

    public async Task<SystemInfo> GetSystemInfoAsync(SnmpDevice device, CancellationToken cancellationToken = default)
    {
        // One GET request carries all five OIDs: one network round trip instead of five.
        var variables = await snmp.GetAsync(device, SystemOids, cancellationToken).ConfigureAwait(false);

        // Look values up by OID instead of relying on their order in the response.
        var values = variables.ToDictionary(v => v.Id, v => v.Data);

        return new SystemInfo(
            Name: values[Oids.SysName].ToString(),
            Description: values[Oids.SysDescr].ToString(),
            Location: values[Oids.SysLocation].ToString(),
            Contact: values[Oids.SysContact].ToString(),
            Uptime: ((TimeTicks)values[Oids.SysUpTime]).ToTimeSpan());
    }
}
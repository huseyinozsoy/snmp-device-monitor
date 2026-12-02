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
    
    public async Task<IReadOnlyList<InterfaceInfo>> GetInterfacesAsync(SnmpDevice device, CancellationToken cancellationToken = default)
    {
        // Walk both tables at the same time; they share the same row index (ifIndex).
        var ifTableWalk = snmp.WalkAsync(device, Oids.IfEntry, cancellationToken);
        var ifXTableWalk = snmp.WalkAsync(device, Oids.IfXEntry, cancellationToken);
        await Task.WhenAll(ifTableWalk, ifXTableWalk).ConfigureAwait(false);

        var ifTable = SnmpTable.Parse(Oids.IfEntry, ifTableWalk.Result);
        var ifXTable = SnmpTable.Parse(Oids.IfXEntry, ifXTableWalk.Result); // may be empty on old devices

        return ifTable.RowIndexes
            .Select(i => new InterfaceInfo(
                Index: i,
                Name: ifXTable.GetString(i, IfXColumn.Name) ?? ifTable.GetString(i, IfColumn.Descr) ?? $"if{i}",
                Description: ifTable.GetString(i, IfColumn.Descr) ?? "",
                Type: ifTable.GetInt32(i, IfColumn.Type) ?? 0,
                Mtu: ifTable.GetInt32(i, IfColumn.Mtu) ?? 0,
                MacAddress: FormatMac(ifTable.GetBytes(i, IfColumn.PhysAddress)),
                AdminStatus: (InterfaceStatus)(ifTable.GetInt32(i, IfColumn.AdminStatus) ?? (int)InterfaceStatus.Unknown),
                OperStatus: (InterfaceStatus)(ifTable.GetInt32(i, IfColumn.OperStatus) ?? (int)InterfaceStatus.Unknown),
                // Prefer ifXTable: its speed is in Mbps and its counters are 64-bit.
                SpeedMbps: ifXTable.GetUInt32(i, IfXColumn.HighSpeed) ?? (ifTable.GetUInt32(i, IfColumn.Speed) ?? 0) / 1_000_000,
                InOctets: ifXTable.GetUInt64(i, IfXColumn.HCInOctets) ?? ifTable.GetUInt32(i, IfColumn.InOctets) ?? 0,
                OutOctets: ifXTable.GetUInt64(i, IfXColumn.HCOutOctets) ?? ifTable.GetUInt32(i, IfColumn.OutOctets) ?? 0,
                InErrors: ifTable.GetUInt32(i, IfColumn.InErrors) ?? 0,
                OutErrors: ifTable.GetUInt32(i, IfColumn.OutErrors) ?? 0))
            .ToList();
    }

    // ifPhysAddress is raw bytes, not text. Loopback interfaces have none.
    private static string FormatMac(byte[]? bytes) =>
        bytes is { Length: > 0 } ? string.Join(":", bytes.Select(b => b.ToString("x2"))) : "-";
}
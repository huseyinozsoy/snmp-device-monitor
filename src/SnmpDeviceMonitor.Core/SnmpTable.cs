using Lextm.SharpSnmpLib;

namespace SnmpDeviceMonitor.Core;

/// <summary>
/// A walk returns a table as a flat list of values whose OIDs look like
/// &lt;entry&gt;.&lt;column&gt;.&lt;row index&gt;. This class regroups them into rows.
/// </summary>
/// <remarks>
/// Assumes a single-number row index, which is true for ifTable and ifXTable
/// (the index is ifIndex). Some tables use multi-part indexes, e.g. an IP address.
/// </remarks>
public sealed class SnmpTable
{
    private readonly Dictionary<int, Dictionary<int, ISnmpData>> _rows = [];

    public static SnmpTable Parse(ObjectIdentifier entry, IEnumerable<Variable> variables)
    {
        var table = new SnmpTable();
        var prefixLength = entry.ToNumerical().Length;

        foreach (var variable in variables)
        {
            var parts = variable.Id.ToNumerical();
            if (parts.Length != prefixLength + 2)
            {
                continue; // not <entry>.<column>.<index>
            }

            var column = (int)parts[prefixLength];
            var rowIndex = (int)parts[prefixLength + 1];

            if (!table._rows.TryGetValue(rowIndex, out var row))
            {
                table._rows[rowIndex] = row = [];
            }

            row[column] = variable.Data;
        }

        return table;
    }

    public IEnumerable<int> RowIndexes => _rows.Keys.Order();

    public bool IsEmpty => _rows.Count == 0;

    public string? GetString(int row, int column) =>
        Get(row, column) is OctetString value ? value.ToString() : null;

    public byte[]? GetBytes(int row, int column) =>
        Get(row, column) is OctetString value ? value.GetRaw() : null;

    public int? GetInt32(int row, int column) =>
        Get(row, column) is Integer32 value ? value.ToInt32() : null;

    public uint? GetUInt32(int row, int column) => Get(row, column) switch
    {
        Counter32 value => value.ToUInt32(),
        Gauge32 value => value.ToUInt32(),
        _ => null,
    };

    public ulong? GetUInt64(int row, int column) =>
        Get(row, column) is Counter64 value ? value.ToUInt64() : null;

    private ISnmpData? Get(int row, int column) =>
        _rows.TryGetValue(row, out var values) && values.TryGetValue(column, out var data) ? data : null;
}
using Lextm.SharpSnmpLib;

namespace SnmpDeviceMonitor.Core;

/// <summary>
/// Standard MIB-II object identifiers (SNMPv2-MIB, RFC 3418 and IF-MIB, RFC 2863).
/// The trailing ".0" marks the single instance of a scalar value.
/// </summary>
public static class Oids
{
    // system group: 1.3.6.1.2.1.1
    public static readonly ObjectIdentifier SysDescr = new("1.3.6.1.2.1.1.1.0");
    public static readonly ObjectIdentifier SysUpTime = new("1.3.6.1.2.1.1.3.0");
    public static readonly ObjectIdentifier SysContact = new("1.3.6.1.2.1.1.4.0");
    public static readonly ObjectIdentifier SysName = new("1.3.6.1.2.1.1.5.0");
    public static readonly ObjectIdentifier SysLocation = new("1.3.6.1.2.1.1.6.0");

    // ifTable entry: 1.3.6.1.2.1.2.2.1.<column>.<ifIndex>
    public static readonly ObjectIdentifier IfEntry = new("1.3.6.1.2.1.2.2.1");

    // ifXTable entry (adds names and 64-bit counters): 1.3.6.1.2.1.31.1.1.1.<column>.<ifIndex>
    public static readonly ObjectIdentifier IfXEntry = new("1.3.6.1.2.1.31.1.1.1");
}

/// <summary>Column numbers inside <see cref="Oids.IfEntry"/>.</summary>
public static class IfColumn
{
    public const int Descr = 2;
    public const int Type = 3;
    public const int Mtu = 4;
    public const int Speed = 5;          // bits per second, 32-bit: tops out at ~4.3 Gbps
    public const int PhysAddress = 6;
    public const int AdminStatus = 7;
    public const int OperStatus = 8;
    public const int InOctets = 10;      // 32-bit counter
    public const int InErrors = 14;
    public const int OutOctets = 16;     // 32-bit counter
    public const int OutErrors = 20;
}

/// <summary>Column numbers inside <see cref="Oids.IfXEntry"/>.</summary>
public static class IfXColumn
{
    public const int Name = 1;
    public const int HCInOctets = 6;     // 64-bit counter
    public const int HCOutOctets = 10;   // 64-bit counter
    public const int HighSpeed = 15;     // megabits per second
}
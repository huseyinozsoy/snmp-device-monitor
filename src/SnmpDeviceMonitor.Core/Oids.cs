using Lextm.SharpSnmpLib;

namespace SnmpDeviceMonitor.Core;

/// <summary>
/// Standard MIB-II object identifiers (SNMPv2-MIB, RFC 3418).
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
}
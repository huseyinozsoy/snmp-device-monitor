using System.Net;
using SnmpDeviceMonitor.Core;

SnmpDevice[] devices =
[
    new("switch-01", new IPEndPoint(IPAddress.Loopback, 1161)),
    new("switch-02", new IPEndPoint(IPAddress.Loopback, 1162)),
    new("switch-03", new IPEndPoint(IPAddress.Loopback, 1163)),
];

var reader = new DeviceReader(new SnmpClient(timeout: TimeSpan.FromSeconds(2)));

// Query all devices in parallel, then print them in a stable order.
var reports = await Task.WhenAll(devices.Select(async device =>
{
    try
    {
        var system = reader.GetSystemInfoAsync(device);
        var interfaces = reader.GetInterfacesAsync(device);
        await Task.WhenAll(system, interfaces);
        return Format(device, system.Result, interfaces.Result);
    }
    catch (SnmpTimeoutException ex)
    {
        return $"[FAIL] {ex.Message}\n";
    }
}));

foreach (var report in reports)
{
    Console.WriteLine(report);
}

static string Format(SnmpDevice device, SystemInfo system, IReadOnlyList<InterfaceInfo> interfaces)
{
    var lines = new List<string>
    {
        $"{system.Name} ({device.Endpoint}) | up {system.Uptime:hh\\:mm\\:ss} | {system.Location}",
        $"  {"#",-3}{"Name",-8}{"Type",-10}{"Admin",-7}{"Oper",-7}{"Mbps",8}  {"MAC",-19}{"In bytes",14}{"Out bytes",14}",
    };

    lines.AddRange(interfaces.Select(i =>
        $"  {i.Index,-3}{i.Name,-8}{TypeName(i.Type),-10}{i.AdminStatus,-7}{i.OperStatus,-7}{i.SpeedMbps,8}  {i.MacAddress,-19}{i.InOctets,14:N0}{i.OutOctets,14:N0}"));

    return string.Join('\n', lines) + "\n";
}

// A few common IANAifType values; real switches report many more.
static string TypeName(int type) => type switch
{
    6 => "ethernet",
    24 => "loopback",
    _ => $"type {type}",
};
using System.Diagnostics;
using System.Net;
using SnmpDeviceMonitor.Core;

SnmpDevice[] devices =
[
    new("switch-01", new IPEndPoint(IPAddress.Loopback, 1161)),
    new("switch-02", new IPEndPoint(IPAddress.Loopback, 1162)),
    new("switch-03", new IPEndPoint(IPAddress.Loopback, 1163)),
    // Same device as switch-01 but with a wrong community string: expect a timeout.
    new("switch-01 (wrong community)", new IPEndPoint(IPAddress.Loopback, 1161), Community: "wrong"),
];

var reader = new DeviceReader(new SnmpClient(timeout: TimeSpan.FromSeconds(2)));
var stopwatch = Stopwatch.StartNew();

// Query all devices in parallel: total time is the slowest device, not the sum.
var results = await Task.WhenAll(devices.Select(async device =>
{
    try
    {
        var info = await reader.GetSystemInfoAsync(device);
        return $"""
            [OK]   {device.Name} ({device.Endpoint})
                   sysName:     {info.Name}
                   sysDescr:    {info.Description}
                   sysLocation: {info.Location}
                   sysContact:  {info.Contact}
                   sysUpTime:   {info.Uptime:hh\:mm\:ss}
            """;
    }
    catch (SnmpTimeoutException ex)
    {
        return $"[FAIL] {ex.Message}";
    }
}));

foreach (var result in results)
{
    Console.WriteLine(result);
    Console.WriteLine();
}

Console.WriteLine($"Done in {stopwatch.ElapsedMilliseconds} ms");
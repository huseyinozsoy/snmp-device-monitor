using System.Net;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SnmpDeviceMonitor.Api;
using SnmpDeviceMonitor.Core;

var builder = WebApplication.CreateBuilder(args);

// Bind the "Snmp" section of appsettings.json and fail at startup if it is wrong,
// instead of on the first request.
builder.Services.AddOptions<SnmpOptions>()
    .Bind(builder.Configuration.GetSection(SnmpOptions.SectionName))
    .Validate(o => o.Devices.Count > 0, "Snmp:Devices must list at least one device.")
    .Validate(o => o.Devices.All(d => IPAddress.TryParse(d.Host, out _)), "Every Snmp:Devices Host must be an IP address.")
    .Validate(o => o.Devices.DistinctBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Count() == o.Devices.Count,
        "Snmp:Devices names must be unique.")
    .ValidateOnStart();

// Singletons: none of these hold per-request state.
builder.Services.AddSingleton<DeviceRegistry>();
builder.Services.AddSingleton<ISnmpClient>(sp =>
    new SnmpClient(TimeSpan.FromMilliseconds(sp.GetRequiredService<IOptions<SnmpOptions>>().Value.TimeoutMs)));
builder.Services.AddSingleton<DeviceReader>();

// Errors as RFC 9457 problem details; SNMP failures get their own status codes.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SnmpExceptionHandler>();

// Enums as text ("Up") instead of numbers (1).
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();
app.UseExceptionHandler();

var devices = app.MapGroup("/devices");

devices.MapGet("/", (DeviceRegistry registry) =>
    registry.All.Select(d => new DeviceSummary(d.Name, d.Endpoint.Address.ToString(), d.Endpoint.Port)));

devices.MapGet("/{name}", async (string name, DeviceRegistry registry, DeviceReader reader, CancellationToken ct) =>
    registry.Find(name) is { } device
        ? Results.Ok(await reader.GetSystemInfoAsync(device, ct))
        : UnknownDevice(name));

devices.MapGet("/{name}/interfaces", async (string name, DeviceRegistry registry, DeviceReader reader, CancellationToken ct) =>
    registry.Find(name) is { } device
        ? Results.Ok(await reader.GetInterfacesAsync(device, ct))
        : UnknownDevice(name));

app.Run();

static IResult UnknownDevice(string name) => Results.Problem(
    statusCode: StatusCodes.Status404NotFound,
    title: "Unknown device",
    detail: $"No device named '{name}' is configured.");
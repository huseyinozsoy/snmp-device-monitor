# snmp-device-monitor

A small C# / .NET 10 tool that monitors network devices over SNMP v2c.
I am building it step by step to learn industrial networking: SNMP, MIBs and device integration.

## What it does

- Reads device identity (MIB-II `system` group) with a single multi-OID GET request
- Reads interface tables (`ifTable` + `ifXTable`) with GETBULK walks, preferring 64-bit counters
- Serves the results from a REST API as JSON, with RFC 9457 problem details for errors
- Runs against simulated devices: Net-SNMP agents in Podman containers

## Design notes

- **Explicit timeouts.** SharpSnmpLib's async API has no timeout, so over UDP a request that
  never gets a reply waits forever. The client owns the socket and closes it when the timeout
  fires. With SNMP v2c a wrong community string looks exactly like a device that is down:
  the agent does not reply at all.
- **GETBULK instead of GETNEXT.** One request returns up to 25 values, so an interface table
  takes a few round trips instead of one per value.
- **Tables are regrouped on the client.** A walk returns values column by column
  (`<entry>.<column>.<ifIndex>`); `SnmpTable` turns them back into rows.
- **64-bit counters first.** 32-bit `ifInOctets` wraps after ~4.3 GB (about 34 seconds at
  1 Gbps), so `ifHCInOctets` from `ifXTable` is used when the device has it.
- **Gateway status codes.** Unknown device → 404, device did not answer → 504,
  device answered with an SNMP error → 502.
- **Config is validated at startup.** A bad device list stops the app before it serves requests.

## Project layout

```
devices/                    Containerfile and snmpd.conf for the simulated devices
scripts/devices.sh          starts and stops three simulated switches
src/
  SnmpDeviceMonitor.Core    SNMP client, table parsing, domain models
  SnmpDeviceMonitor.Api     ASP.NET Core minimal API
  SnmpDeviceMonitor.Cli     console app for quick experiments
```

## Run it

Requirements: .NET 10 SDK and Podman (Docker works too: replace `podman` with `docker` in the script).

```bash
./scripts/devices.sh up
dotnet run --project src/SnmpDeviceMonitor.Api
curl http://localhost:5080/devices/switch-01/interfaces
```

## API

| Method | Path | Returns |
|---|---|---|
| GET | `/devices` | Configured devices (community strings are never returned) |
| GET | `/devices/{name}` | sysName, sysDescr, sysLocation, sysContact, uptime |
| GET | `/devices/{name}/interfaces` | Interfaces with admin/oper status, MAC address and traffic counters |

## Roadmap

- [x] Simulated devices with Podman
- [x] System info with GET
- [x] Interface tables with GETBULK
- [x] REST API
- [ ] Periodic polling and per-interface traffic rates (bps)
- [ ] SNMP SET and a trap receiver
- [ ] Tests
- [ ] NETCONF / YANG
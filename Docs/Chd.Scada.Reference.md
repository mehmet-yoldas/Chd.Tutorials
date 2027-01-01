# Chd.Scada Reference

Detailed reference for [Chd.Scada](https://www.nuget.org/packages/Chd.Scada/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Scada.svg)](https://www.nuget.org/packages/Chd.Scada/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Scada.svg)](https://www.nuget.org/packages/Chd.Scada/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

**Chd.Scada** is an industrial device-communication library for .NET 10. It reads and writes OPC UA, Modbus, Siemens S7, and serial scales, and it keeps going when a link drops. The package does not know recipes, batches, quality lots, or ERP.

### What Does It Do?

- **One driver contract:** `IPlcDriver` covers connect, read, write, batch read, and subscribe for every protocol.
- **OPC UA, Modbus, S7, serial scale:** Each device gets its own driver from `IPlcDriverFactory`. Drivers are not registered in DI.
- **Mock driver:** Sine, ramp, random, constant, and scripted values so the rest of the plant can run with no PLC.
- **Timeouts and reconnect:** Every connect and request is bounded. A lost link retries with exponential backoff and jitter.
- **Quality:** A dead link publishes `TagQuality.Bad`. The last number can stay, but it is never reported as `Good`.
- **Scaling and byte order:** Shared linear scaling and four Modbus word orders.
- **Polling:** `ITagPoller` groups tags by device and poll interval and raises `TagValueReceived`.
- **Clock:** Delays, reconnect, and timestamps go through `TimeProvider`.

### Who Is It For?

- **Plant and SCADA developers** who need a .NET 10 client for field devices
- **Teams** that must keep polling when a PLC or a switch drops
- **Test and office builds** that should exercise the same pipeline with `MockPlcDriver`

---

## Table of Contents

- [Why Chd.Scada?](#why-chdscada)
- [Installation](#installation)
- [Quick Start Guide](#quick-start-guide)
  - [1 Register devices and tags](#1-register-devices-and-tags)
  - [2 Read a sample](#2-read-a-sample)
  - [3 Run without a PLC](#3-run-without-a-plc)
- [Real-World Tutorials](#real-world-tutorials)
- [API Reference](#api-reference)
- [FAQ](#faq)
- [Troubleshooting](#troubleshooting)
- [Best Practices](#best-practices)
- [Package Dependencies](#package-dependencies)
- [Contributing](#contributing)
- [License](#license)
- [Related CHD Packages](#related-chd-packages)
- [Support](#support)
- [Authors](#authors)

---

## Tired of a Different Client for Every PLC?

Each protocol brings its own timeout, endianness, and reconnect story. **Chd.Scada** puts that behind one driver and one sample type.

### 😫 The Problem

Each protocol library has its own client, timeout and failure mode:

```csharp
// ❌ A new client, a new timeout, and a new failure mode for every rack
var plc = new Plc(CpuType.S71200, "192.168.1.10", 0, 1);
plc.Open();
var raw = (uint)plc.Read("DB1.DBD0");
```

### ✅ The Solution

Describe the device and its tags once, and the library creates the right driver:

```csharp
builder.Services.AddChdScada(options =>
{
    options.Devices.Add(new DeviceConfig
    {
        PlantId = 1,
        DeviceId = 10,
        Name = "Mixer PLC",
        Protocol = ProtocolType.ModbusTcp,
        Endpoint = "192.168.1.10:502",
        UnitId = 1,
    });
    options.Tags.Add(new TagDefinition
    {
        PlantId = 1,
        DeviceId = 10,
        TagId = 100,
        Code = "MIX1.TEMP",
        Address = "HR:0",
        DataType = TagDataType.Float32,
        Scaling = new ScalingConfig(0, 1000, 0, 150, Clamp: true),
        Unit = "C",
    });
});
```

---

## Why Chd.Scada?

| Problem | Without Chd.Scada | With Chd.Scada |
|---------|-------------------|----------------|
| **Several protocols** | A different client and error type per vendor | `IPlcDriver` for OPC UA, Modbus, S7, scale, and mock |
| **A dropped cable** | The poll loop throws and stops | Backoff reconnect, and subscribers receive `TagQuality.Bad` |
| **A slow device** | The caller waits forever | `ConnectTimeoutMs` (5000) and `RequestTimeoutMs` (3000) |
| **Word order** | Ad-hoc byte swaps | `ByteOrder`: ABCD, DCBA, BADC, CDAB |
| **Raw counts** | Scaling copied into every screen | `Eng = EngMin + (Raw - RawMin) * (EngMax - EngMin) / (RawMax - RawMin)` |
| **No PLC on the desk** | `#if DEBUG` stubs | `MockPlcDriver` with a `TimeProvider` |

---

## Installation

Install the package with the .NET CLI:

```bash
dotnet add package Chd.Scada --version 10.0.3
```

**NuGet Package Manager:**

```powershell
Install-Package Chd.Scada -Version 10.0.3
```

**Package Reference (.csproj):**

```xml
<PackageReference Include="Chd.Scada" Version="10.0.3" />
```

---

## Quick Start Guide

### 1 Register devices and tags

Register the devices and the tags to poll in `Program.cs`:

```csharp
using Chd.Scada;

builder.Services.AddChdScada(options =>
{
    options.AutoStartPoller = true;
    options.OfflineBufferCapacity = 10000;
    options.Devices.Add(new DeviceConfig
    {
        PlantId = 1,
        DeviceId = 10,
        Name = "Mixer PLC",
        Protocol = ProtocolType.ModbusTcp,
        Endpoint = "192.168.1.10:502",
        UnitId = 1,
        ConnectTimeoutMs = 5000,
        RequestTimeoutMs = 3000,
        ReconnectInitialDelayMs = 1000,
        ReconnectMaxDelayMs = 60000,
    });
    options.Tags.Add(new TagDefinition
    {
        PlantId = 1,
        DeviceId = 10,
        TagId = 100,
        Code = "MIX1.TEMP",
        Name = "Mixer temperature",
        Address = "HR:0",
        DataType = TagDataType.Float32,
        PollIntervalMs = 1000,
        ByteOrder = ByteOrder.BigEndian,
        Scaling = new ScalingConfig(0, 1000, 0, 150, Clamp: true),
        Unit = "C",
    });
});
```

`AddChdScada` validates the options before it returns. Existing registrations are kept (`TryAdd`). Passwords and connection secrets are not written to the log.

### 2 Read a sample

The poller is a hosted service when `AutoStartPoller` is true. Subscribe to every sample:

```csharp
public sealed class LiveTags : IHostedService
{
    private readonly ITagPoller _poller;

    public LiveTags(ITagPoller poller) => _poller = poller;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _poller.TagValueReceived += OnSample;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _poller.TagValueReceived -= OnSample;
        return Task.CompletedTask;
    }

    private Task OnSample(TagValue sample, CancellationToken cancellationToken)
    {
        // sample.Quality is Good, Bad, or Uncertain. Timestamps are UTC.
        return Task.CompletedTask;
    }
}
```

A one-shot read uses the factory. Drivers are created per device. Dispose them.

```csharp
var driver = factory.Create(device);
await driver.ConnectAsync(cancellationToken);
TagValue sample = await driver.ReadAsync(tag, cancellationToken);
await driver.DisposeAsync();
```

### 3 Run without a PLC

Add a device with the `Mock` protocol to generate values without hardware:

```csharp
options.Devices.Add(new DeviceConfig
{
    PlantId = 1,
    DeviceId = 99,
    Name = "Office mock",
    Protocol = ProtocolType.Mock,
    Endpoint = "mock",
});
```

`MockPlcDriver` also accepts a script at runtime: `SetConstant`, `SetSine`, `SetRandom`, `SetRamp`, and `SetScenario`. `SimulateDisconnectAsync` publishes `Bad` and the next read throws `IOException`.

---

## Real-World Tutorials

### Tutorial 1: Mixer temperature over Modbus

Holding register 0 is a float in big-endian words. The raw span 0..1000 is scaled to 0..150 °C and clamped. Adjacent holding registers on the same device are read in one request. One request never asks for more than 125 registers.

Addresses accept `HR`, `IR`, `DI`, and `C`/`COIL` with an optional count (`HR:0:2`), and Modicon `0xxxx`, `1xxxx`, `3xxxx`, and `4xxxx`.

### Tutorial 2: Siemens S7

An S7 device needs the CPU type, rack and slot, and its tags use S7 addresses such as `DB1.DBD0`:

```csharp
options.Devices.Add(new DeviceConfig
{
    PlantId = 1,
    DeviceId = 20,
    Name = "Furnace",
    Protocol = ProtocolType.S7,
    Endpoint = "192.168.1.20",
    CpuType = "S71200",
    Rack = 0,
    Slot = 1,
});
options.Tags.Add(new TagDefinition
{
    PlantId = 1,
    DeviceId = 20,
    TagId = 200,
    Code = "FUR.TEMP",
    Address = "DB1.DBD0",
    DataType = TagDataType.Float32,
});
```

Connect uses `Plc.OpenAsync(CancellationToken)`. If open fails, the socket is closed.

### Tutorial 3: OPC UA

An OPC UA device uses the endpoint URL and, optionally, a security mode and credentials:

```csharp
options.Devices.Add(new DeviceConfig
{
    PlantId = 1,
    DeviceId = 30,
    Protocol = ProtocolType.OpcUa,
    Endpoint = "opc.tcp://192.168.1.30:4840",
    SecurityMode = "SignAndEncrypt",
    Username = "scada",
    Password = builder.Configuration["OpcUa:Password"],
});
```

`SecurityMode` of `None` selects an unsecured endpoint. Untrusted server certificates are accepted only when the device parameter `AcceptUntrustedServerCertificate` is `true`, and that choice is logged. Subscriptions are rebuilt after a reconnect. The password is never logged.

---

## API Reference

### Registration

`AddChdScada` registers the driver factory, tag registry, poller and offline buffer:

```csharp
services.AddChdScada(options => { });
```

| Member | Default | Purpose |
|--------|---------|---------|
| `Devices` | empty | Catalog loaded into `ITagRegistry` |
| `Tags` | empty | Catalog loaded into `ITagRegistry` |
| `AutoStartPoller` | `true` | Register `TagPoller` as a hosted service |
| `OfflineBufferCapacity` | `10000` | Bound for `InMemoryOfflineBuffer` |

By default the device and tag catalog is loaded into `ITagRegistry` while the registry is resolved from DI. Set `LoadRegistryInHostedService` (default `false`) to load it asynchronously in an `IHostedService` during startup instead:

```csharp
builder.Services.AddChdScada(o =>
{
    o.LoadRegistryInHostedService = true;
});
```

The poller does **not** write the offline buffer. The plant application decides what to keep when the path above the device is down. A full buffer drops the oldest sample.

### `IPlcDriver`

Every driver implements `IPlcDriver`:

```csharp
Task ConnectAsync(CancellationToken cancellationToken);
Task DisconnectAsync(CancellationToken cancellationToken);
Task<TagValue> ReadAsync(TagDefinition tag, CancellationToken cancellationToken);
Task<IReadOnlyList<TagValue>> ReadBatchAsync(IReadOnlyList<TagDefinition> tags, CancellationToken cancellationToken);
Task WriteAsync(TagDefinition tag, object value, CancellationToken cancellationToken);
Task<IAsyncDisposable> SubscribeAsync(IReadOnlyList<TagDefinition> tags, Func<TagValue, CancellationToken, Task> onValue, CancellationToken cancellationToken);
```

- A link failure throws and starts reconnect.
- A bad address or a request timeout returns `TagQuality.Bad`.
- Writing a `ReadOnly` tag throws `InvalidOperationException`.
- Calls on one driver are queued. The driver is safe for overlapping callers.

### Quality and time

`TagValue.TimestampUtc` is UTC. If the device does not send a time, the library uses `TimeProvider.GetUtcNow()`. Do not use `DateTime.Now`.

`TagQuality` is `Good`, `Bad`, or `Uncertain`.

### Byte order

| `ByteOrder` | 32-bit layout |
|-------------|---------------|
| `BigEndian` | ABCD |
| `LittleEndian` | DCBA |
| `MidBigEndian` | BADC |
| `MidLittleEndian` | CDAB |

The default is `BigEndian`.

---

## FAQ

### **1. Does this package start batches or talk to ERP?**

No. It produces `TagValue` samples. History and alarms are `Chd.Scada.Historian` and `Chd.Scada.Alerts`. Recipes and ERP stay in the plant application.

### **2. Why OPC Foundation 2.0.2?**

2.0.3 and later need Microsoft.Extensions 11. This package stays on Extensions 10.0.x. 2.0.2 is the last stable OPC Foundation package that restores on that line. Its license file is the OPC Foundation MIT license.

### **3. What happens when the cable is pulled?**

Subscribers receive the last value with `Quality = Bad`. Reconnect starts at `ReconnectInitialDelayMs` and is capped by `ReconnectMaxDelayMs`. A successful connect resets the delay. OPC UA subscriptions are created again after the link returns.

### **4. Can I host two plants in one process?**

Yes. `PlantId`, `DeviceId`, and `TagId` are `int`. `TagDefinition.Code` is the readable code and is unique inside a plant.

---

## Troubleshooting

### **Issue:** Every read returns `Bad` and the log shows a reconnect

**Cause:** The endpoint does not answer inside `ConnectTimeoutMs` or `RequestTimeoutMs`.

**Fix:** Check the address, rack, and slot. Raise the timeouts only if the device is far away. A timeout on one request is `Bad`. A dead socket throws and reconnects.

---

### **Issue:** A Modbus float is nonsense but the quality is `Good`

**Cause:** The word order does not match the device.

**Fix:** Set `ByteOrder`. The usual alternatives are `MidLittleEndian` (CDAB) and `LittleEndian` (DCBA).

---

### **Issue:** Scaling never changes the value

**Cause:** `RawMax` equals `RawMin`. That span is rejected and the raw value is kept.

**Fix:** Set a non-zero raw span. `Bool` and `String` tags are not scaled.

---

## Best Practices

1. **✅ Set both timeouts** on every device. The defaults are 5000 ms to connect and 3000 ms per request.
2. **✅ Dispose drivers** with `DisposeAsync` so poll loops and sessions stop.
3. **✅ Treat `Bad` as stale.** Do not show the last number as a live measurement.
4. **✅ Keep secrets out of logs.** The library does not log passwords. Do not add them in your own handlers.
5. **✅ Use `Mock` in tests** and a fake `TimeProvider`. Do not depend on a real PLC or a serial port.
6. **⚠️ Do not register drivers in DI.** Create them from `IPlcDriverFactory` so each device has its own connection.

---

## Package Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| OPCFoundation.NetStandard.Opc.Ua | 2.0.2 | OPC UA client (MIT) |
| FluentModbus | 5.3.2 | Modbus TCP and RTU |
| S7netplus | 0.20.0 | Siemens S7. Connect uses `OpenAsync` |
| System.IO.Ports | 10.0.16 | Serial scales |
| Polly | 8.9.1 | Reconnect backoff |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | `AddChdScada` |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.16 | Poller hosted service |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 | Structured logs |
| Microsoft.Extensions.Options | 10.0.16 | `ScadaOptions` |

Microsoft.Extensions packages stay on 10.0.x.

---

## Contributing

Found a bug? Have a feature request?

1. **Issues:** [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues)
2. **Pull Requests:** [GitHub PRs](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls)
3. **Discussions:** [GitHub Discussions](https://github.com/mehmet-yoldas/Chd.Tutorials)

---

## License

This package is **free and open-source** under the MIT License.

OPC Foundation.NetStandard.Opc.Ua 2.0.2 is distributed under the [OPC Foundation MIT license](https://opcfoundation.org/license/mit.html).

---

## Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-------|
| **Chd.Scada.Historian** | TimescaleDB historian for `TagValue` samples | [NuGet](https://www.nuget.org/packages/Chd.Scada.Historian) |
| **Chd.Scada.Alerts** | ISA-18.2 alarms, email, and webhooks | [NuGet](https://www.nuget.org/packages/Chd.Scada.Alerts) |
| **Chd.Common** | Shared infrastructure primitives | [NuGet](https://www.nuget.org/packages/Chd.Common) |

---

## Support

If Chd.Scada saves you time, consider:

-  **Star the repo** on [GitHub](https://github.com/mehmet-yoldas/Chd.Tutorials)
-  **Share with your team**
-  **Report bugs** to help us improve

---

## Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

---

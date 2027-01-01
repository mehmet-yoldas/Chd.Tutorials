# Chd.Scada.Historian Reference

Detailed reference for [Chd.Scada.Historian](https://www.nuget.org/packages/Chd.Scada.Historian/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Scada.Historian.svg)](https://www.nuget.org/packages/Chd.Scada.Historian/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Scada.Historian.svg)](https://www.nuget.org/packages/Chd.Scada.Historian/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

**Chd.Scada.Historian** stores tag samples in TimescaleDB and reads them back as raw rows or trend buckets. It targets .NET 10. The package does not know recipes, batches, quality lots, or ERP. It depends on `Chd.Scada` for `TagValue` and `TagQuality`.

### What Does It Do?

- **Non-blocking enqueue:** Samples pass a change filter, then enter a bounded channel. The PLC poll loop is not blocked unless you choose `BufferFullMode.Wait`.
- **Change filter:** `WriteOnlyOnChange`, a percent deadband, a heartbeat, and every quality change.
- **Binary COPY:** Batches are written with Npgsql binary `COPY`, not row-by-row inserts.
- **TimescaleDB schema:** Idempotent hypertable, index, compression, and retention.
- **Trend queries:** `time_bucket` averages, min, max, last, and count. Every query is parameterized and filtered by `plant_id`.
- **Failed batches:** Retries, then a JSONL file or a log. The writer does not crash.
- **Clock:** Flush and retry delays use `TimeProvider`.

### Who Is It For?

- **SCADA developers** who need a historian next to `Chd.Scada`
- **Trend screens** that should query one plant at a time
- **Plants** that already run TimescaleDB and want compression and retention policies

---

## Table of Contents

- [Why Chd.Scada.Historian?](#why-chdscadahistorian)
- [Installation](#-installation)
- [Quick Start Guide](#-quick-start-guide)
  - [1. Register the historian](#1-register-the-historian)
  - [2. Create the hypertable](#2-create-the-hypertable)
  - [3. Enqueue and query](#3-enqueue-and-query)
- [Real-World Tutorials](#real-world-tutorials)
- [API Reference](#api-reference)
- [FAQ](#-faq)
- [Troubleshooting](#troubleshooting)
- [Best Practices](#best-practices)
- [Package Dependencies](#package-dependencies)
- [Contributing](#contributing)
- [License](#-license)
- [Related CHD Packages](#-related-chd-packages)
- [Support](#support)
- [Authors](#-authors)

---

## Tired of Inserting One Row per Sample?

A one-second poll of a few hundred tags will stall if each sample is an INSERT, and it will fill the disk if unchanged values are stored. **Chd.Scada.Historian** filters first and writes in batches.

### 😫 The Problem

Inserting each sample with its own statement makes the poll loop wait on the database:

```csharp
// ❌ The poll loop waits on the database
await using var cmd = new NpgsqlCommand("INSERT INTO tag_history ...", connection);
await cmd.ExecuteNonQueryAsync();
```

### ✅ The Solution

Queue the sample and read a trend later:

```csharp
await writer.EnqueueAsync(HistoryPoint.FromTagValue(sample), cancellationToken);

var trend = await reader.QueryDownsampledAsync(new HistoryQuery
{
    PlantId = 1,
    TagIds = [100],
    FromUtc = from,
    ToUtc = to,
    Interval = DownsampleInterval.Min1,
    MaxPoints = 500,
},
cancellationToken);
```

---

## Why Chd.Scada.Historian?

| Problem | Without Chd.Scada.Historian | With Chd.Scada.Historian |
|---------|---------------------------|------------------------|
| **Poll loop latency** | Each sample waits for SQL | `EnqueueAsync` returns after a channel write |
| **Unchanged values** | Every poll becomes a row | On-change, deadband, and heartbeat |
| **A full buffer** | The process allocates until it dies | `DropOldest`, `DropNewest`, or `Wait`, plus `DroppedCount` |
| **A down database** | The poller throws | Retry, then JSONL or a log. The service stays up |
| **Trend SQL** | String-built queries | Parameterized Dapper and `time_bucket` |
| **Schema drift** | A manual script per environment | `EnsureSchemaAsync` is safe to run again |

---

## 📦 Installation

Install the package with the .NET CLI:

```bash
dotnet add package Chd.Scada.Historian --version 10.0.3
```

**NuGet Package Manager:**

```powershell
Install-Package Chd.Scada.Historian -Version 10.0.3
```

**Package Reference (.csproj):**

```xml
<PackageReference Include="Chd.Scada.Historian" Version="10.0.3" />
```

`Chd.Scada` is a dependency. Install it in the same application that produces `TagValue`.

---

## 🚀 Quick Start Guide

### 1. Register the historian

Register the writer, reader and schema initializer with the TimescaleDB connection string:

```csharp
using Chd.Scada.Historian;

builder.Services.AddChdScadaHistorian(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("Timescale")!;
    options.TableName = "tag_history";
    options.BatchSize = 500;
    options.FlushIntervalMs = 1000;
    options.MaxBufferCapacity = 50000;
    options.BufferFullMode = BufferFullMode.DropOldest;
    options.WriteOnlyOnChange = true;
    options.DeadbandPercent = 0.5;
    options.HeartbeatSeconds = 60;
    options.CompressionAfterDays = 7;
    options.RetentionDays = 365;
    options.MaxRetryCount = 3;
    options.FailedBatchPath = @"D:\scada\failed-history";
});
```

Options are validated before `AddChdScadaHistorian` returns. The connection string is never logged.

### 2. Create the hypertable

Call this once at startup. Calling it again is safe.

```csharp
await app.Services.GetRequiredService<IHistorianSchemaInitializer>()
    .EnsureSchemaAsync(CancellationToken.None);
```

That checks the TimescaleDB extension, creates `tag_history` as a hypertable on `ts`, adds `ix_tag_history_plant_tag_ts` on `(plant_id, tag_id, ts DESC)`, and adds compression (`segmentby plant_id, tag_id`, `orderby ts DESC`) and retention policies.

### 3. Enqueue and query

Wire the poller yourself. This package does not subscribe to `ITagPoller` for you.

```csharp
poller.TagValueReceived += async (sample, cancellationToken) =>
{
    await writer.EnqueueAsync(HistoryPoint.FromTagValue(sample), cancellationToken);
};
```

`FromTagValue` stores bool as 0 or 1, numbers as `double`, and strings as text.

```csharp
IReadOnlyDictionary<int, HistoryPoint> latest =
    await reader.GetLatestAsync(plantId: 1, tagIds: [100, 101], cancellationToken);
```

`HistoryQuery.ToUtc` is exclusive. `QueryRawAsync` thins the rows when `MaxPoints` is exceeded. `QueryDownsampledAsync` widens the bucket instead, and it rejects `DownsampleInterval.Raw`.

---

## Real-World Tutorials

Tutorials and working samples are available in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

### Tutorial 1: One plant, two tags, one minute trend

This query returns one-minute buckets for two tags of plant 1 over the last eight hours:

```csharp
var points = await reader.QueryDownsampledAsync(new HistoryQuery
{
    PlantId = 1,
    TagIds = [100, 101],
    FromUtc = DateTimeOffset.UtcNow.AddHours(-8),
    ToUtc = DateTimeOffset.UtcNow,
    Interval = DownsampleInterval.Min1,
    MaxPoints = 500,
},
cancellationToken);

foreach (var point in points)
{
    // point.BucketUtc, Avg, Min, Max, Last, SampleCount
}
```

If the requested interval would return more than `MaxPoints` buckets, the reader steps through 1 second, 10 seconds, 1 minute, 5 minutes, 15 minutes, 1 hour, and 1 day until the estimate fits.

### Tutorial 2: A database that is down during the shift

The writer flushes when `BatchSize` rows are waiting or when `FlushIntervalMs` elapses. A failed `COPY` is retried `MaxRetryCount` times with exponential backoff (`200 ms * 2^(attempt-1)`). If it still fails and `FailedBatchPath` is set, the batch is written as `batch-{guid}.jsonl`. The hosted service keeps running. Shutdown flushes whatever is still in the buffer.

### Tutorial 3: What is stored

| Column | Npgsql type |
|--------|-------------|
| `ts` | `TimestampTz` (UTC) |
| `plant_id` | `Integer` |
| `tag_id` | `Integer` |
| `numeric_value` | `Double`, null when the sample is text |
| `text_value` | `Text`, null when the sample is numeric |
| `quality` | `Smallint` (`TagQuality`) |

The table name is taken from `HistorianOptions.TableName` and must match `^[A-Za-z_][A-Za-z0-9_]*$`. Values are never concatenated into SQL.

---

## API Reference

### `IHistorianWriter`

`IHistorianWriter` queues samples and reports the buffer state:

```csharp
ValueTask EnqueueAsync(HistoryPoint point, CancellationToken cancellationToken);
ValueTask EnqueueAsync(IEnumerable<HistoryPoint> points, CancellationToken cancellationToken);
```

The filter runs before the buffer. The first sample for a `(PlantId, TagId)` is kept. A quality change is always kept. An equal value is skipped when `WriteOnlyOnChange` is true. A numeric change smaller than `|last| * DeadbandPercent / 100` is skipped. `HeartbeatSeconds` stores an unchanged value once the sample time has moved that far.

`DroppedCount` increases when `DropOldest` or `DropNewest` discards a point. Only `Wait` blocks the caller.

### `IHistorianReader`

`IHistorianReader` reads raw rows, trend buckets and the latest sample of each tag:

```csharp
Task<IReadOnlyList<HistoryPoint>> QueryRawAsync(HistoryQuery query, CancellationToken cancellationToken);
Task<IReadOnlyList<DownsampledPoint>> QueryDownsampledAsync(HistoryQuery query, CancellationToken cancellationToken);
Task<IReadOnlyDictionary<int, HistoryPoint>> GetLatestAsync(int plantId, IReadOnlyList<int> tagIds, CancellationToken cancellationToken);
```

### Defaults

| Option | Default |
|--------|---------|
| `TableName` | `tag_history` |
| `BatchSize` | 500 |
| `FlushIntervalMs` | 1000 |
| `MaxBufferCapacity` | 50000 |
| `BufferFullMode` | `DropOldest` |
| `WriteOnlyOnChange` | `true` |
| `DeadbandPercent` | 0 |
| `HeartbeatSeconds` | 0 |
| `CompressionAfterDays` | 7 |
| `RetentionDays` | 365 |
| `MaxRetryCount` | 3 |
| `FailedBatchPath` | null |

---

## ❓ FAQ

### **1. Does enqueue write to TimescaleDB immediately?**

No. It filters and queues. The hosted writer flushes on batch size or on the flush interval. That is what keeps the poll loop off the database.

### **2. Do I have to call `EnsureSchemaAsync`?**

Yes, once at startup. The writer does not create the hypertable by itself.

### **3. Can a query see another plant?**

No. Raw, trend, and latest queries always filter on `plant_id`.

### **4. Where do alarms live?**

Not here. `Chd.Scada.Alerts` does not reference this package, and this package does not reference it.

---

## Troubleshooting

### **Issue:** `EnqueueAsync` throws or never returns

**Cause:** `BufferFullMode` is `Wait` and the writer cannot flush.

**Fix:** Use `DropOldest` or `DropNewest` on a plant network. Reserve `Wait` for a path where losing a sample is worse than waiting.

---

### **Issue:** The trend is empty after a successful enqueue

**Cause:** The schema was not created, the flush has not run, or `ToUtc` excludes the sample. `ToUtc` is exclusive.

**Fix:** Call `EnsureSchemaAsync`. Wait for a flush or stop the host so the remaining buffer is written. Query with `ToUtc` past the sample time.

---

### **Issue:** Rows appear under the wrong table

**Cause:** `TableName` is not a single identifier, or two applications use different names.

**Fix:** Use a name such as `tag_history`. The option is validated at registration.

---

## Best Practices

1. **✅ Filter before you store.** Leave `WriteOnlyOnChange` on unless you need every poll.
2. **✅ Set `FailedBatchPath`** on a disk that survives a database outage.
3. **✅ Call `EnsureSchemaAsync` at startup** and treat a second call as a no-op.
4. **✅ Pass UTC `DateTimeOffset`.** The `ts` column is `timestamptz`.
5. **⚠️ Do not build SQL around `TableName`.** The library quotes the validated identifier. Query values stay parameters.
6. **⚠️ Do not enqueue from a path that cannot tolerate `Wait`.** The default is `DropOldest`.

---

## Package Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Chd.Scada | 10.0.2 | `TagValue` and `TagQuality` |
| Npgsql | 10.0.4 | Binary `COPY` and the data source |
| Dapper | 2.1.100 | Parameterized reads |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | `AddChdScadaHistorian` |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.16 | Writer hosted service |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 | Structured logs |
| Microsoft.Extensions.Options | 10.0.16 | `HistorianOptions` |

Microsoft.Extensions and Npgsql stay on 10.0.x.

---

## Contributing

Found a bug? Have a feature request?

1. **Issues:** [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues)
2. **Pull Requests:** [GitHub PRs](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls)
3. **Discussions:** [GitHub Discussions](https://github.com/mehmet-yoldas/Chd.Tutorials)

---

## 📄 License

This package is **free and open-source** under the MIT License.

---

## 🔗 Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-------|
| **Chd.Scada** | OPC UA, Modbus, S7, serial scale, and mock drivers | [NuGet](https://www.nuget.org/packages/Chd.Scada) |
| **Chd.Scada.Alerts** | ISA-18.2 alarms, email, and webhooks | [NuGet](https://www.nuget.org/packages/Chd.Scada.Alerts) |
| **Chd.Common** | Shared infrastructure primitives | [NuGet](https://www.nuget.org/packages/Chd.Common) |

---

## Support

If Chd.Scada.Historian saves you time, consider:

- **Star the repo** on [GitHub](https://github.com/mehmet-yoldas/Chd.Tutorials)
- **Share with your team**
- **Report bugs** to help us improve

---

## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

---

## Acknowledgements

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

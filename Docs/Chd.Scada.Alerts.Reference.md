# Chd.Scada.Alerts Reference

Detailed reference for [Chd.Scada.Alerts](https://www.nuget.org/packages/Chd.Scada.Alerts/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Scada.Alerts.svg)](https://www.nuget.org/packages/Chd.Scada.Alerts/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Scada.Alerts.svg)](https://www.nuget.org/packages/Chd.Scada.Alerts/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

**Chd.Scada.Alerts** evaluates tag samples against alarm rules, keeps an ISA-18.2 state machine, and sends email or webhook notifications. It targets .NET 10. SMS is only the `ISmsAlarmNotifier` contract. The plant application supplies the provider. The package does not know recipes, batches, quality lots, or ERP.

### What Does It Do?

- **ISA-18.2 states:** `Normal`, `ActiveUnack`, `ActiveAck`, and `ClearedUnack`, with only the six transitions in the standard table used here.
- **Hysteresis:** High alarms and low alarms use a deadband so a value sitting on the threshold does not chatter.
- **On-delay and off-delay:** One pending delay per rule, measured with `TimeProvider`. No timer is created per sample.
- **Bad quality:** A `Bad` sample is not compared with thresholds. Only `CommLost` rules see it.
- **Notifications:** Email (MailKit) and JSON webhooks. One failure is logged and does not stop the others.
- **Store:** `InMemoryAlarmStore` is the default. A database store belongs in the plant application and replaces `IAlarmStore`.

### Who Is It For?

- **Control-room developers** who need acknowledge, return-to-normal, and shelving-free ISA-18.2 states
- **Plants** that already have `Chd.Scada` samples and want alarms without a second polling stack
- **Teams** that will plug in their own SMS provider behind `ISmsAlarmNotifier`

---

## Table of Contents

- [Why Chd.Scada.Alerts?](#why-chdscadaalerts)
- [Installation](#-installation)
- [Quick Start Guide](#-quick-start-guide)
  - [1. Register notifications](#1-register-notifications)
  - [2. Load rules](#2-load-rules)
  - [3. Evaluate and acknowledge](#3-evaluate-and-acknowledge)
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

## Tired of Alarms That Chatter on the Threshold?

A value that wobbles around a limit will raise and clear on every poll if there is no deadband and no delay. **Chd.Scada.Alerts** keeps one state machine per rule and one pending delay.

### 😫 The Problem

Without a deadband, every poll above the limit sends a new notification:

```csharp
// ❌ Every poll above 80 opens a new alarm, including noise
if (temperature > 80)
{
    await smtp.SendAsync("temperature high");
}
```

### ✅ The Solution

Load a rule with a deadband and delays, then evaluate each sample:

```csharp
await engine.LoadRulesAsync(
[
    new AlarmRule
    {
        RuleId = 1,
        PlantId = 1,
        TagId = 100,
        ConditionType = AlarmConditionType.Hi,
        Threshold = 80,
        Deadband = 2,
        OnDelaySeconds = 5,
        OffDelaySeconds = 5,
        Severity = AlarmSeverity.Critical,
        MessageTemplate = "{TagCode} yüksek: {Value}",
    },
],
cancellationToken);

await engine.EvaluateAsync(sample, cancellationToken);
```

The alarm becomes `ActiveUnack` only after the value stays above 80 for 5 seconds. It clears only after the value stays below 78 for 5 seconds.

---

## Why Chd.Scada.Alerts?

| Problem | Without Chd.Scada.Alerts | With Chd.Scada.Alerts |
|---------|--------------------------|------------------------|
| **Threshold noise** | A new alarm on every poll | Deadband plus one open instance per rule |
| **A short spike** | The operator is paged immediately | `OnDelaySeconds` / `OffDelaySeconds` |
| **A lost PLC** | The last good number trips a high alarm | `Bad` quality skips thresholds and feeds `CommLost` |
| **Acknowledge** | A custom flag on the row | `ActiveUnack` → `ActiveAck`, and `ClearedUnack` → `Normal` |
| **A failed webhook** | The evaluator throws | The failure is logged. Other notifiers still run |
| **SMS vendor** | The alarm core depends on one provider | `ISmsAlarmNotifier` is a contract only |

---

## 📦 Installation

Install the package with the .NET CLI:

```bash
dotnet add package Chd.Scada.Alerts --version 10.0.3
```

**NuGet Package Manager:**

```powershell
Install-Package Chd.Scada.Alerts -Version 10.0.3
```

**Package Reference (.csproj):**

```xml
<PackageReference Include="Chd.Scada.Alerts" Version="10.0.3" />
```

`Chd.Scada` comes along as a dependency. Register `ITagRegistry` in the same process if message templates should show tag codes.

---

## 🚀 Quick Start Guide

### 1. Register notifications

Register the alarm engine and, optionally, email and webhook notifications:

```csharp
using Chd.Scada.Alerts;

builder.Services.AddChdScadaAlerts(options =>
{
    options.EvaluationTickMs = 500;
    options.MinSeverityForNotification = AlarmSeverity.Warning;
    options.NotifyOnClear = true;
    options.Smtp = new SmtpOptions
    {
        Host = "smtp.plant.local",
        Port = 587,
        UseSsl = true,
        From = "alarms@plant.local",
        Recipients = ["operator@plant.local"],
    };
    options.Webhooks.Add(new WebhookOptions
    {
        Url = "https://plant.local/hooks/alarms",
        TimeoutMs = 5000,
        Headers = { ["X-Plant"] = "1" },
    });
});
```

`Smtp` null skips email. An empty `Webhooks` list skips HTTP. Options are validated before the call returns. The SMTP password is never logged.

`UseSsl` true uses MailKit `SecureSocketOptions.Auto`. False uses no encryption. `Port` defaults to 587.

### 2. Load rules

Pass the alarm rules to the engine before samples are evaluated:

```csharp
await engine.LoadRulesAsync(rules, cancellationToken);
```

`{TagCode}` comes from `ITagRegistry.GetTag` when that tag is loaded. Otherwise the token is the tag id. `{Value}`, `{TagId}`, `{PlantId}`, `{Quality}`, `{Severity}`, `{Threshold}`, `{RuleId}`, and `{State}` are always available.

Disabled rules are stored and skipped. A duplicate `RuleId` throws. High, low, and deviation rules require `Threshold`. Deviation also requires `ReferenceValue`.

### 3. Evaluate and acknowledge

Call `EvaluateAsync` from the poller. It returns the instances whose state changed. It does not wait for email or HTTP.

```csharp
poller.TagValueReceived += async (sample, cancellationToken) =>
{
    await engine.EvaluateAsync(sample, cancellationToken);
};

AlarmInstance? acked = await engine.AcknowledgeAsync(
    alarmId, user: "operator", note: "seen", cancellationToken);
```

A missing id returns null. An alarm that is already acknowledged returns the current instance and does not throw.

`EvaluationTickMs` (default 500) completes a delay even when no new sample arrives. `0` turns that tick off.

---

## Real-World Tutorials

Tutorials and working samples are available in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

### Tutorial 1: High temperature with hysteresis

| Value | Latch |
|-------|--------|
| Above `Threshold` | Sets (alarm can raise after on-delay) |
| Between `Threshold - Deadband` and `Threshold` | Holds |
| Below `Threshold - Deadband` | Clears (alarm can return after off-delay) |

`Lo` and `LoLo` are the mirror: trip below `Threshold`, reset above `Threshold + Deadband`.

Deviation trips when `|value - ReferenceValue|` is greater than `Threshold`, and resets when the distance is below `Threshold - Deadband`.

### Tutorial 2: Communication loss

A `CommLost` rule needs no threshold:

```csharp
new AlarmRule
{
    RuleId = 2,
    PlantId = 1,
    TagId = 100,
    ConditionType = AlarmConditionType.CommLost,
    Severity = AlarmSeverity.Critical,
    MessageTemplate = "{TagCode} iletişim yok",
}
```

`Chd.Scada` already publishes `TagQuality.Bad` when a device disconnects. This rule becomes true on that quality. Analog rules on the same sample are not evaluated, so a frozen number cannot open a high alarm during the outage.

`Uncertain` still evaluates thresholds. Only `Bad` is reserved for `CommLost`.

### Tutorial 3: The six transitions

| Current | Event | Next |
|---------|-------|------|
| `Normal` | Condition true after on-delay | `ActiveUnack` |
| `ActiveUnack` | Operator acknowledge | `ActiveAck` |
| `ActiveUnack` | Condition false after off-delay | `ClearedUnack` |
| `ActiveAck` | Condition false after off-delay | `Normal` |
| `ClearedUnack` | Operator acknowledge | `Normal` |
| `ClearedUnack` | Condition true again | `ActiveUnack` |

The last row does not wait for on-delay. The same `AlarmInstance` becomes active again.

There is at most one open instance per rule. `GetActiveAlarmsAsync` returns every state except `Normal`.

---

## API Reference

### `IAlarmEngine`

`IAlarmEngine` evaluates samples, acknowledges alarms, lists active alarms and loads rules:

```csharp
Task<IReadOnlyList<AlarmInstance>> EvaluateAsync(TagValue value, CancellationToken cancellationToken);
Task<AlarmInstance?> AcknowledgeAsync(long alarmInstanceId, string user, string? note, CancellationToken cancellationToken);
Task<IReadOnlyList<AlarmInstance>> GetActiveAlarmsAsync(int plantId, CancellationToken cancellationToken);
Task LoadRulesAsync(IEnumerable<AlarmRule> rules, CancellationToken cancellationToken);
event Func<AlarmInstance, AlarmState, CancellationToken, Task>? AlarmStateChanged;
```

Different tags can be evaluated in parallel. The same rule is evaluated one call at a time.

Notifications are started after the state is saved. `EvaluateAsync` does not await them. Acknowledge does not send a notification. `NotifyOnClear` covers the process returning to normal (`ClearedUnack`, and `ActiveAck` → `Normal`).

`MinSeverityForNotification` uses the enum order `Info` < `Warning` < `Critical` < `Emergency`.

### `IAlarmNotifier`

A notifier receives each alarm state change that should be sent:

```csharp
Task NotifyAsync(AlarmInstance instance, AlarmState previousState, CancellationToken cancellationToken);
```

`EmailAlarmNotifier` is registered when `Smtp` is set. `WebhookAlarmNotifier` is registered when `Webhooks` is not empty. A webhook posts JSON. `TimeoutMs` applies to each attempt. Delivery retries up to three attempts (the first call plus two retries) with exponential backoff, for `HttpRequestException`, HTTP 408, 429, and 5xx.

`ISmsAlarmNotifier` extends `IAlarmNotifier`. This package does not ship an implementation.

### Defaults

| Option | Default |
|--------|---------|
| `EvaluationTickMs` | 500 |
| `Smtp` | null |
| `Webhooks` | empty |
| `MinSeverityForNotification` | `Info` |
| `NotifyOnClear` | `false` |
| `WebhookOptions.TimeoutMs` | 5000 |
| `SmtpOptions.Port` | 587 |

---

## ❓ FAQ

### **1. Why did a cleared alarm become active without the on-delay?**

`ClearedUnack` plus a true condition goes straight to `ActiveUnack`. On-delay applies when the state is `Normal`.

### **2. Does a bad-quality sample close a high alarm?**

No. Threshold rules are left as they are, including a pending delay, until a sample that is not `Bad` arrives. `CommLost` is evaluated on that sample.

### **3. Can I store alarms in PostgreSQL?**

Replace `IAlarmStore`. `InMemoryAlarmStore` is the default so the library does not take a database dependency. `AlarmInstance.Id` is `long`.

### **4. Where is the tag history?**

In `Chd.Scada.Historian`. This package does not reference it.

---

## Troubleshooting

### **Issue:** The alarm never raises even though the value is above the limit

**Cause:** On-delay has not elapsed, the rule is disabled, or the sample quality is `Bad`.

**Fix:** Wait for `OnDelaySeconds`, or set it to 0 for an immediate raise. Confirm `Enabled` is true and `Quality` is not `Bad`. With no new samples, the tick (`EvaluationTickMs`) completes the delay.

---

### **Issue:** The operator is not emailed

**Cause:** Severity is below `MinSeverityForNotification`, `Smtp` was not set, or the recipients list failed validation.

**Fix:** `AddChdScadaAlerts` throws `OptionsValidationException` when the host, from address, or recipients are missing. Info alarms are skipped when the minimum is `Warning`.

---

### **Issue:** `{TagCode}` shows a number

**Cause:** `ITagRegistry` is not registered, or the tag has no code.

**Fix:** Register the registry from `Chd.Scada` and load the tag before evaluation. The fallback is `TagId`.

---

### **Issue:** Acknowledge threw nothing and the state did not change

**Cause:** The alarm is already `ActiveAck` or `Normal`, or the id does not exist.

**Fix:** A missing id returns null. An already acknowledged alarm returns the current instance. That is intentional.

---

## Best Practices

1. **✅ Set a deadband** on every analog rule that sits near a noisy measurement.
2. **✅ Use on-delay for spikes** and off-delay so a brief dip does not clear the alarm.
3. **✅ Add a `CommLost` rule** per tag you care about. Do not infer a lost link from a frozen number.
4. **✅ Keep notification work off the evaluator.** The engine already does. Do not block inside a notifier.
5. **⚠️ Do not put the SMTP password in a log message.** The notifier never writes it.
6. **⚠️ Do not add a second open instance for the same rule.** The engine keeps one.

---

## Package Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Chd.Scada | 10.0.2 | `TagValue`, `TagQuality`, `ITagRegistry` |
| MailKit | 4.18.2 | SMTP (MIT) |
| Polly | 8.9.1 | Webhook retry |
| Microsoft.Extensions.Http | 10.0.16 | `IHttpClientFactory` for webhooks |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | `AddChdScadaAlerts` |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.16 | Evaluation tick |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 | Structured logs |
| Microsoft.Extensions.Options | 10.0.16 | `AlarmOptions` |

Microsoft.Extensions packages stay on 10.0.x.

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
| **Chd.Scada.Historian** | TimescaleDB historian for `TagValue` samples | [NuGet](https://www.nuget.org/packages/Chd.Scada.Historian) |
| **Chd.Common** | Shared infrastructure primitives | [NuGet](https://www.nuget.org/packages/Chd.Common) |

---

## Support

If Chd.Scada.Alerts saves you time, consider:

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

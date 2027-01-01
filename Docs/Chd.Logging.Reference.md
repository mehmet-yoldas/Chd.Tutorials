# Chd.Logging Reference

Detailed reference for [Chd.Logging](https://www.nuget.org/packages/Chd.Logging/).

## Contents

- [🧐 About](#-about)
- [Features](#features)
- [📦 Installing](#-installing)
- [🚀 Getting Started](#-getting-started)
- [Configuration](#configuration)
- [Usage](#usage)
- [Supported Sinks](#supported-sinks)
- [Test Results](#test-results)
- [✍️ Authors](#-authors)
- [Acknowledgements](#acknowledgements)

---


## 🧐 About

**Chd.Logging** is a logging library for .NET 8 and .NET 10. Mark a method with `[Logged]` and every call is written through Serilog: the method name, arguments, return value, execution time, and any exception. You can also write messages yourself with the static `Logger` class.

Logging is added automatically at build time. No extra setup is needed.

---

## Features

- Aspect-oriented logging with the `[Logged]` attribute (optional `AspectType` to log only entry, exit, or exceptions)
- Manual logging through `Logger` (`LogInformation`, `LogError`, `LogWarning`, `LogFatal`, `LogTrace`)
- Bundled Serilog configuration that writes to the console, a rolling file, and Graylog (UDP) at the same time
- Log events include method, class, assembly, arguments, return value, and elapsed time
- Works on ASP.NET Core applications (`app.UseLogger()`) and on test or console projects (`UseLogger(null)`)
- Targets .NET 8 (`net8.0`) and .NET 10 (`net10.0`)

---

## 📦 Installing

**Requirements:** [.NET 8 or .NET 10](https://dotnet.microsoft.com/) (`net8.0` or `net10.0`).

```bash
dotnet add package Chd.Logging --version 10.1.5
```

```xml
<ItemGroup>
  <PackageReference Include="Chd.Logging" Version="10.1.5" />
</ItemGroup>
```

That is the only package you need to add. Logging is applied automatically at build time. No extra setup is needed.

If the project already has a `FodyWeavers.xml` file, add `<MethodBoundaryAspect />` to it so `[Logged]` runs with your other weavers:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Weavers xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
         xsi:noNamespaceSchemaLocation="FodyWeavers.xsd">
  <MethodBoundaryAspect />
</Weavers>
```

If the same project also references Chd.Caching, the two packages share a single MethodBoundaryAspect weaver run; you do not need to change anything.

### Upgrading from earlier versions

Earlier versions of this package asked you to install `MethodBoundaryAspect.Fody` (and Fody) yourself. That setup keeps working: you can upgrade this package and leave those references and a `FodyWeavers.xml` file in place.

You may optionally remove the manual `Fody` and `MethodBoundaryAspect.Fody` package references; weaving is included in this package. If you keep a `FodyWeavers.xml` file, it must contain `<MethodBoundaryAspect />`.

A successful build prints lines similar to:

```text
Chd.Logging: weaving MethodBoundaryAspect into YourProject
Fody/MethodBoundaryAspect: Executing weaver MethodBoundaryAspect v2.0.150
```

---

## 🚀 Getting Started

Call `UseLogger` once at startup so Serilog is configured from `appsettings.json`.

In `Program.cs` for an ASP.NET Core application:

```csharp
var builder = WebApplication.CreateBuilder(args);
// ... register other services
var app = builder.Build();
app.UseLogger();
```

In a test or console project, where there is no `IApplicationBuilder`:

```csharp
LoggingDependencyInjectionExtensions.UseLogger(null);
```

`UseLogger` requires an `appsettings.json` file next to the application (the file itself is not optional). The file must contain a `LogConfig` section, described below. If `LogConfig` is missing, `UseLogger` writes a reminder to the console and returns without configuring Serilog.

`AddLogger()` on `IServiceCollection` is equivalent to `UseLogger(null)`.

---

## Configuration

Add a `LogConfig` section to `appsettings.json`:

```json
{
  "LogConfig": {
    "ApplicationName": "YourApp",
    "Server": "localhost",
    "Port": "3003",
    "Path": "C:\\Logs\\YourApp\\log.txt",
    "PathFormat": "C:\\Logs\\YourApp\\log-.txt",
    "FileSizeLimitBytes": 1073741824,
    "RetainedFileCountLimit": 10,
    "IsLogSessionInfo": false
  }
}
```

| Key | Used for | Default |
|-----|----------|---------|
| `ApplicationName` | Serilog `ApplicationName` property | (none) |
| `Server` | Graylog host (`hostnameOrAddress`) | (none) |
| `Port` | Graylog UDP port | (none) |
| `Path` | File sink path | (none) |
| `PathFormat` | File sink rolling path | (none) |
| `FileSizeLimitBytes` | File size limit before rolling | `1073741824` (1 GB) |
| `RetainedFileCountLimit` | How many rolled files to keep | `10` |
| `IsLogSessionInfo` | Stored on `AppSettings.IsLogSessionInfo` | `false` |

These values are substituted into the embedded Serilog configuration. Console, file, and Graylog sinks are all enabled together; there is no `Sink` switch in this package, and there is no Microsoft SQL Server sink.

The process must be able to write to `Path`, and it must be able to reach the Graylog address you set. If Graylog is not running, Serilog may report sink errors at runtime; file and console output are still written.

---

## Usage

### Aspect-Oriented Logging

Add `[Logged]` to a method. The attribute is in the global namespace, so no extra `using` is required.

```csharp
public class LoggingTestController : ControllerBase
{
    [Logged]
    [Route("Sum")]
    [HttpGet]
    public int? Sum(int a, int b)
    {
        return a + b;
    }
}
```

Each call is logged at three points by default:

- **On entry:** method name and arguments.
- **On exit:** arguments, return value (JSON), and execution time in milliseconds. If the method returns `Task` or `Task<T>`, the exit log is written when the task completes, without blocking the calling thread. If the task fails, the failure is logged as an error.
- **On exception:** exception message, stack trace, and arguments.

You can limit this with `AspectType`:

```csharp
using Chd.Logging.Enums;

[Logged(AspectType.OnException)]
public void MayFail() { /* ... */ }
```

`AspectType` values are `OnEntry`, `OnExit`, `OnException`, and `All` (the default).

---

### Manual Logging

`Logger` is in the `Chd.Logging.Utils` namespace. `UseLogger` must have been called first, otherwise Serilog has no sink configuration.

```csharp
using Chd.Logging.Utils;

Logger.LogInformation("Custom info message...", "Some Topic");
Logger.LogWarning("Something looks off", "Some Topic");
Logger.LogError(ex.Message, "Some Topic");
Logger.LogFatal("Cannot continue", "Some Topic");
Logger.LogTrace("Detailed trace of the calling method");
Logger.CloseAndFlush();
```

Signatures:

- `LogInformation(string message, string title = "")`
- `LogWarning(string message, string title = "")`
- `LogError(string message, string title = "")` — takes a message, not an exception object
- `LogFatal(string message, string title = "")`
- `Log(string message, LogType logType, string title = "", [CallerMemberName] string method = "")`
- `LogTrace(string message)` — includes the caller's method, type, and module in the title
- `CloseAndFlush()` — flushes Serilog

---

## Supported Sinks

The embedded Serilog configuration always writes to all three of the following:

- **Console:** standard Serilog console output
- **File:** rolling file at `Path` / `PathFormat`, with daily rolling and the size and retained-file limits from `LogConfig` (`Serilog.Sinks.File`)
- **Graylog:** UDP to `Server`:`Port`, via [Serilog.Sinks.Graylog](https://github.com/DirtyPaws/Serilog.Sinks.Graylog)

This package does not include a Microsoft SQL Server sink.

---

## Test Results

A typical `[Logged]` call produces two information events (entry and exit), or an error event if the method throws. The message text looks like this:

```text
The LoggingTests.Sum method started working with "[2,0]" parameters.
The LoggingTests.Sum method successfully completed with input ("[2,0]") and returned (2). ExecutionTimeMs: 0ms
The LoggingTests.Sum method failed("...") with the input ("[2,0]"). Stack trace: "..."
```

Each Serilog event is also enriched with `MethodName`, `ClassName`, `AssamblyName`, `ParameterValues`, `ReturnValueJson`, `AspectEvent`, `MessageType`, and `LoggingTime`.

More working samples, unit tests, load tests and benchmarks for CHD packages are available in the public [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) repository.

---

## ✍️ Authors

- [Mehmet Yoldaş](https://www.linkedin.com/in/mehmet-yoldas/)

See also other [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas).

---

## Acknowledgements

- [Serilog](https://serilog.net/)
- [Graylog](https://www.graylog.org/)
- [MethodBoundaryAspect.Fody](https://github.com/vescon/MethodBoundaryAspect.Fody)

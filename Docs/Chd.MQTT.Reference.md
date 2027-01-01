# Chd.MQTT Reference

Detailed reference for [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT/).

## Contents

- [Setting Up MQTT](#setting-up-mqtt)
- [Why Chd.MQTT?](#why-chdmqtt)
- [📦 Installation](#-installation)
- [🚀 Quick Start Guide](#-quick-start-guide)
- [Configuration Reference](#configuration-reference)
- [Real-World Tutorials](#real-world-tutorials)
- [API Reference](#api-reference)
- [Best Practices](#best-practices)
- [Troubleshooting](#troubleshooting)
- [❓ FAQ](#-faq)
- [🔗 Related CHD Packages](#-related-chd-packages)
- [Contributing](#contributing)
- [✍️ Authors](#-authors)
- [📄 License](#-license)

**Chd.MQTT** is an MQTT client and server library for .NET 8 and .NET 10 applications. It can be used for IoT devices, real-time messaging, and pub/sub architectures. Built on MQTTnet with simplified configuration and automatic service registration.

### What Does It Do?

Chd.MQTT provides production-ready MQTT infrastructure:
- **MQTT Server:** Host your own MQTT broker in ASP.NET Core apps
- **MQTT Client:** Subscribe to topics and handle messages with simple callbacks
- **Auto Configuration:** Load MQTT settings from `appsettings.json`
- **Hosted Services:** Background services for continuous server/client operation
- **Topic-Based Routing:** Subscribe to specific topics with custom handlers
- **Easy Testing:** Test with MQTT Box or any MQTT client tool

### Who Is It For?

- **IoT Developers** building device-to-cloud communication
- **Real-Time Apps** needing lightweight pub/sub messaging
- **Microservices** using event-driven architecture
- **Home Automation** projects with MQTT-enabled devices
- **Telemetry Systems** collecting sensor data from edge devices

---


## Setting Up MQTT

Every IoT project needs MQTT. **Chd.MQTT** registers an MQTTnet broker and client in one line.

### 😫 The Problem

Setting up an MQTTnet broker and client by hand takes a lot of configuration.
```csharp
// ❌ Manual MQTT setup (50+ lines per project):
var mqttFactory = new MqttFactory();
var mqttServerOptions = new MqttServerOptionsBuilder()
    .WithDefaultEndpoint()
    .WithDefaultEndpointPort(1883)
    .WithConnectionValidator(context => { /* validation */ })
    .Build();
var mqttServer = mqttFactory.CreateMqttServer(mqttServerOptions);
await mqttServer.StartAsync();

var mqttClient = mqttFactory.CreateMqttClient();
var mqttClientOptions = new MqttClientOptionsBuilder()
    .WithTcpServer("localhost", 1883)
    .WithCredentials("username", "password")
    .Build();
await mqttClient.ConnectAsync(mqttClientOptions);
// ... plus message handlers, reconnection logic, hosted services...
```

### ✅ The Solution

Chd.MQTT registers the broker and a subscribing client with one call.
```csharp
// ✅ One line MQTT server + client
builder.Services.AddMQTTServer<MyMessageHandler, MQTTServerServiceBase>("temperature");

// ✅ Custom message handler
public class MyMessageHandler : MQTTClientServiceBase
{
    public MyMessageHandler(string topic) : base(topic)
    {
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        Console.WriteLine($"Temperature: {message}°C");

        return Task.CompletedTask;
    }
}
```

---

## Why Chd.MQTT?

| Problem | Without Chd.MQTT | With Chd.MQTT |
|---------|------------------|---------------|
| **Server Setup** | 50+ lines of MQTTnet configuration | 1 line: `.AddMQTTServer<TClientService, TServerService>()` |
| **Client Setup** | Manual connection, options, credentials | Auto-configured from `appsettings.json` |
| **Message Handling** | Custom event handlers, delegates | Override `ApplicationMessageReceivedAsync()` |
| **Background Services** | Manual `IHostedService` implementation | Built-in hosted services |
| **Configuration** | Hardcoded or manual config reading | `appsettings.json` auto-loading |
| **Reconnection** | Manual retry logic | Built-in with MQTTnet.Extensions |

**Key Benefits:**
- **Less code** - No MQTT boilerplate; registers the broker and client together
- **MQTTnet** - Based on MQTTnet 4.3.3
- **Clean APIs** - Inherit `MQTTClientServiceBase` for custom logic
- **Flexible** - Supports both server and client in same app
- **Well-tested** - Used in CHD IoT projects
- **Easy debugging** - Test with MQTT Box or any MQTT client

---

## 📦 Installation

Install the package with the .NET CLI, the NuGet Package Manager or a package reference.

```bash
dotnet add package Chd.MQTT --version 10.1.1
```

**NuGet Package Manager:**
```powershell
Install-Package Chd.MQTT -Version 10.1.0
```

**Package Reference (.csproj):**
```xml
<PackageReference Include="Chd.MQTT" Version="10.1.1" />
```

---

## 🚀 Quick Start Guide

### Step 1: MQTT Server + Client Setup

**Step 1: Add Configuration**

```json
// appsettings.json
{
  "MQTT": {
    "UserName": "iot_device",
    "Password": "secure_password",
    "Host": "localhost",
    "Port": "1883"
  }
}
```

**Step 2: Create Message Handler**

`AddMQTTServer` creates the handler through dependency injection and passes the topic to its constructor. Add any services the handler needs as constructor parameters.

```csharp
public class TemperatureHandler : MQTTClientServiceBase
{
    private readonly ILogger<TemperatureHandler> _logger;

    public TemperatureHandler(string topic, ILogger<TemperatureHandler> logger)
        : base(topic)
    {
        _logger = logger;
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        _logger.LogInformation($"Temperature received: {message}°C");
        
        // Parse and process message
        if (double.TryParse(message, out double temp))
        {
            if (temp > 30)
                _logger.LogWarning("High temperature alert!");
        }

        return Task.CompletedTask;
    }
}
```

**Step 3: Register Services**

```csharp
// Program.cs
using Chd.MQTT;
using Chd.MQTT.Extensions;

var builder = WebApplication.CreateBuilder(args);

// ✅ Register MQTT server + client with one line
builder.Services.AddMQTTServer<TemperatureHandler, MQTTServerServiceBase>("temperature");

var app = builder.Build();
app.Run();
```

Your app now:
- ✅ Hosts an MQTT broker on port 1883
- ✅ Subscribes to `temperature` topic
- ✅ Handles messages in `TemperatureHandler`

---

### Step 2: Custom Message Handler

**Handle multiple topics:**

Each handler instance subscribes to one topic or one wildcard topic. Use a wildcard such as `sensors/#`, or call `AddMQTTServer` for each topic.

```csharp
public class SensorHandler : MQTTClientServiceBase
{
    private readonly IHubContext<SensorHub> _hub;
    private readonly IServiceScopeFactory _scopeFactory;

    public SensorHandler(string topic, IHubContext<SensorHub> hub, IServiceScopeFactory scopeFactory)
        : base(topic)
    {
        _hub = hub;
        _scopeFactory = scopeFactory;
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        // Parse JSON payload
        var data = JsonSerializer.Deserialize<SensorData>(message);
        
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SensorDbContext>();

        // Store in database
        db.SensorReadings.Add(new SensorReading
        {
            DeviceId = data.DeviceId,
            Value = data.Value,
            Timestamp = DateTime.UtcNow
        });
        db.SaveChanges();
        
        // Push to web dashboard via SignalR
        _hub.Clients.All.SendAsync("SensorUpdate", data);

        return Task.CompletedTask;
    }
}

public class SensorData
{
    public string DeviceId { get; set; }
    public double Value { get; set; }
    public string Unit { get; set; }
}
```

Handlers live for the lifetime of the application. Inject `IServiceScopeFactory` and create a scope for each message that uses a scoped service, such as a `DbContext`.

---

### Step 3: Testing with MQTT Box

**Download:** [MQTT Explorer](https://mqtt-explorer.com/)

**Connection Settings:**
- **Protocol:** mqtt/tcp
- **Host:** localhost
- **Port:** 1883
- **Username:** iot_device
- **Password:** secure_password

**Publish Test Message:**
1. Connect to your MQTT server
2. Publish to topic: `temperature`
3. Message: `25.5`
4. Watch `ApplicationMessageReceivedAsync()` in your app logs

---

## Configuration Reference

### MQTT Configuration

The `MQTT` section of `appsettings.json` holds the broker address and the credentials.

```json
{
  "MQTT": {
    "UserName": "your_username",
    "Password": "your_password",
    "Host": "localhost",
    "Port": "1883"
  }
}
```

| Property | Required | Description | Default |
|----------|----------|-------------|---------|
| `UserName` | ✅ Yes | MQTT client username | - |
| `Password` | ✅ Yes | MQTT client password | - |
| `Host` | ✅ Yes | MQTT broker hostname/IP | - |
| `Port` | ✅ Yes | MQTT broker port | - |

**Auto-loaded by:** `EnvironmentHelper.GetConfiguration()`

---

## Real-World Tutorials

See the [MQTT tutorial](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Mqtt/Chd.Climate.Api) in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

### Tutorial 1: IoT Telemetry Dashboard

A telemetry handler stores sensor readings and pushes them to a dashboard through SignalR.

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSignalR();
builder.Services.AddDbContext<TelemetryDbContext>();

// ✅ MQTT server + client for telemetry
builder.Services.AddMQTTServer<TelemetryHandler, MQTTServerServiceBase>("sensors/#");

var app = builder.Build();
app.MapRazorPages();
app.MapHub<DashboardHub>("/dashboardHub");
app.Run();

// TelemetryHandler.cs
public class TelemetryHandler : MQTTClientServiceBase
{
    private readonly IHubContext<DashboardHub> _hub;
    private readonly IServiceScopeFactory _scopeFactory;

    public TelemetryHandler(string topic, IHubContext<DashboardHub> hub, IServiceScopeFactory scopeFactory)
        : base(topic)
    {
        _hub = hub;
        _scopeFactory = scopeFactory;
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TelemetryDbContext>();
        
        // Parse sensor data
        var data = JsonSerializer.Deserialize<SensorReading>(message);
        
        // Save to database
        db.SensorReadings.Add(data);
        db.SaveChanges();
        
        // Push to dashboard in real-time
        _hub.Clients.All.SendAsync("NewReading", data);

        return Task.CompletedTask;
    }
}
```

---

### Tutorial 2: Smart Home Automation

A handler can deserialize JSON commands and react to each device.

```csharp
public class SmartHomeHandler : MQTTClientServiceBase
{
    private readonly ILogger<SmartHomeHandler> _logger;
    private readonly IHubContext<SmartHomeHub> _hub;

    public SmartHomeHandler(string topic, ILogger<SmartHomeHandler> logger, IHubContext<SmartHomeHub> hub)
        : base(topic)
    {
        _logger = logger;
        _hub = hub;
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        var command = JsonSerializer.Deserialize<HomeCommand>(message);
        
        switch (command.Device)
        {
            case "light":
                _logger.LogInformation($"Light {command.Action}: {command.Value}");
                _hub.Clients.All.SendAsync("LightUpdate", command);
                break;
                
            case "thermostat":
                _logger.LogInformation($"Thermostat set to: {command.Value}°C");
                _hub.Clients.All.SendAsync("ThermostatUpdate", command);
                break;
                
            case "door":
                _logger.LogWarning($"Door {command.Action}");
                // Trigger security notification
                _hub.Clients.All.SendAsync("SecurityAlert", command);
                break;
        }

        return Task.CompletedTask;
    }
}

public class HomeCommand
{
    public string Device { get; set; } // "light", "thermostat", "door"
    public string Action { get; set; } // "on", "off", "set"
    public string Value { get; set; }  // "25.5", "locked"
}
```

**Test Commands:**
```json
// Turn on living room light
{"Device": "light", "Action": "on", "Value": "100"}

// Set thermostat
{"Device": "thermostat", "Action": "set", "Value": "22.5"}

// Lock front door
{"Device": "door", "Action": "locked", "Value": "true"}
```

---

### Tutorial 3: Industrial Equipment Monitoring

A handler can store machine readings and raise alerts when a threshold is exceeded.

```csharp
public class EquipmentMonitor : MQTTClientServiceBase
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EquipmentMonitor(string topic, IServiceScopeFactory scopeFactory)
        : base(topic)
    {
        _scopeFactory = scopeFactory;
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FactoryDbContext>();
        var alerts = scope.ServiceProvider.GetRequiredService<IAlertService>();
        
        var reading = JsonSerializer.Deserialize<MachineReading>(message);
        
        // Store reading
        db.MachineReadings.Add(reading);
        
        // Check thresholds
        if (reading.Temperature > 85)
        {
            alerts.SendAlert($"Machine {reading.MachineId} overheating: {reading.Temperature}°C");
        }
        
        if (reading.Vibration > 5.0)
        {
            alerts.SendAlert($"Machine {reading.MachineId} excessive vibration: {reading.Vibration}");
        }
        
        db.SaveChanges();

        return Task.CompletedTask;
    }
}

public class MachineReading
{
    public string MachineId { get; set; }
    public double Temperature { get; set; }
    public double Vibration { get; set; }
    public double Pressure { get; set; }
    public DateTime Timestamp { get; set; }
}
```

---

## API Reference

### Extension Methods

The registration method takes the handler type, the server service type and the topic.

```csharp
// Add MQTT server + client with custom handler
services.AddMQTTServer<TClientService, TServerService>(string topic)
    where TClientService : MQTTClientServiceBase
    where TServerService : MQTTServerServiceBase
```

---

### Base Classes

#### **MQTTClientServiceBase**

Handlers derive from `MQTTClientServiceBase` and override `ApplicationMessageReceivedAsync(string)`.
```csharp
public class MQTTClientServiceBase : IHostedService, IDisposable
{
    public MQTTClientServiceBase(string topic);
    public MQTTClientServiceBase();
    
    public string Topic;

    // Override this method to handle messages
    protected virtual Task ApplicationMessageReceivedAsync(string message);
    
    // Lifecycle methods (auto-implemented)
    public Task StartAsync(CancellationToken cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken);
}
```

#### **MQTTServerServiceBase**

`MQTTServerServiceBase` starts the broker and checks the user name and password of connecting clients.
```csharp
public class MQTTServerServiceBase : IHostedService, IDisposable
{
    public Task StartAsync(CancellationToken cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken);
}
```

---

### Sending

`MQTTUtils.SendMessageAsync` connects, waits until the broker accepts the client, then publishes. `SendMessage` does the same work and blocks until the publish finishes, so existing calls keep compiling and the message is no longer sent before the connection is up. Messages sent by these methods are published with the retain flag.

```csharp
var client = await MQTTUtils.SendMessageAsync(config, "sensors/room", payload);
client.Dispose();
```

### Configuration Model

`MQTTConfig` is bound from the `MQTT` section and can be injected as `IOptions<MQTTConfig>`.

```csharp
public class MQTTConfig
{
    public string UserName { get; set; }
    public string Password { get; set; }
    public string Host { get; set; }
    public int Port { get; set; }
}
```

---

## Best Practices

1. **✅ Use topic wildcards** - `sensors/#` to subscribe to all sensors
2. **✅ JSON payloads** - Structured data is easier to parse
3. **✅ Handle exceptions** - Network issues are common in IoT
4. **✅ Use DI in handlers** - Add required services to the handler constructor; use `IServiceScopeFactory` for scoped services
5. **✅ Log all messages** - Debugging distributed systems is hard
6. **QoS levels** - Chd.MQTT has no QoS setting. `MQTTUtils` publishes and handlers subscribe with QoS 0
7. **⚠️ Don't block `ApplicationMessageReceivedAsync()`** - Use `Task.Run()` for heavy work

---

## Troubleshooting

### Issue: "Connection refused" when starting server

**Cause:** Port 1883 already in use

**Fix:**
```json
{
  "MQTT": {
    "Port": "1884" // Use different port
  }
}
```

---

### Issue: Messages not received

**Cause:** Topic mismatch or subscription not active

**Fix:**
```csharp
// Check topic in handler matches published topic
builder.Services.AddMQTTServer<Handler, MQTTServerServiceBase>("exact/topic/name");

// Use wildcards for multiple topics
builder.Services.AddMQTTServer<Handler, MQTTServerServiceBase>("sensors/#");
```

---

### Issue: "Invalid credentials" error

**Cause:** Username/password in `appsettings.json` doesn't match server config

**Fix:**
```json
{
  "MQTT": {
    "UserName": "correct_username",
    "Password": "correct_password"
  }
}
```

---

## ❓ FAQ

### **1. Can I run multiple clients for different topics?**

Yes! Register multiple handlers:

```csharp
services.AddMQTTServer<TemperatureHandler, MQTTServerServiceBase>("temperature");
services.AddMQTTServer<HumidityHandler, MQTTServerServiceBase>("humidity");
```

The first call registers the broker. Each further call adds another handler that uses the same broker.

---

### **2. How do I send messages (publish)?**

Use `MQTTUtils.SendMessageAsync()`:

```csharp
public class SensorService
{
    private readonly MQTTConfig _config;

    public SensorService(IOptions<MQTTConfig> options)
    {
        _config = options.Value;
    }

    public async Task PublishTemperature(double temp)
    {
        using var client = await MQTTUtils.SendMessageAsync(_config, "temperature", temp.ToString());
    }
}
```

---

### **3. Can I use MQTT over TLS/SSL?**

You can publish to an external broker over TLS by passing custom options to `MQTTUtils.SendMessageAsync()`:

```csharp
var options = new MqttClientOptionsBuilder()
    .WithTcpServer("broker.example.com", 8883)
    .WithCredentials("your_username", "your_password")
    .WithTlsOptions(o => o.UseTls())
    .Build();

using var client = await MQTTUtils.SendMessageAsync(options, "temperature", "25.5");
```

The broker and subscribing client registered by `AddMQTTServer` use plain TCP.

---

## 🔗 Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-------|
| **Chd.Common** | Infrastructure primitives (config, extensions, encryption) | [NuGet](https://www.nuget.org/packages/Chd.Common) |
| **Chd.Logging** | Structured logging with Serilog (Graylog, MSSQL, file) | [NuGet](https://www.nuget.org/packages/Chd.Logging) |
| **Chd.Caching** | Redis distributed caching with AOP attributes | [NuGet](https://www.nuget.org/packages/Chd.Caching) |

---

## Contributing

Found a bug? Have a feature request?

1. **Issues:** [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues)
2. **Pull Requests:** [GitHub PRs](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls)

---
## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

---

## 📄 License

This package is **free and open-source** under the MIT License.

---

**Made by the CHD Team**  

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

# Chd.Kafka Reference

Detailed reference for [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka/).

## Contents

- [🧐 About](#-about)
- [Features](#features)
- [📦 Installation](#-installation)
- [Configuration](#configuration)
- [🚀 Quick Start](#-quick-start)
- [Typed Consumers](#typed-consumers)
- [Retry and Dead-Letter Topic](#retry-and-dead-letter-topic)
- [Producing Messages](#producing-messages)
- [Usage Without Dependency Injection](#usage-without-dependency-injection)
- [String Consumers](#string-consumers)
- [API Reference](#api-reference)
- [Tutorials](#tutorials)
- [✍️ Authors](#-authors)

---


## 🧐 About

**Chd.Kafka** is a .NET helper library for Apache Kafka. It handles configuration, the consumer background service, JSON serialization, retries, and dead-letter publishing, so a producer and a typed consumer are each registered with one line.

It is built on [Confluent.Kafka](https://github.com/confluentinc/confluent-kafka-dotnet).

---

## Features

- One-line producer registration: `AddKafkaProducer()`
- One-line typed consumer registration: `AddKafkaConsumer<TConsumer, TMessage>(topic)`
- Typed consumers receive the deserialized message in `HandleAsync`
- A new DI scope for every message, so consumers can take `DbContext`, `ILogger`, and other services in the constructor
- Automatic retry and dead-letter topic support
- `CancellationToken` support for producing and consuming
- Producing without dependency injection through `KafkaUtils` and `KafkaProducer`
- String consumers with `ConsumerServiceBase` and `AddKafkaConsumer<T>(topic)`
- Configuration from `appsettings.json`
- .NET 8 and .NET 10

---

## 📦 Installation

Install the package with the .NET CLI.

```bash
dotnet add package Chd.Kafka --version 10.1.3
```

---

## Configuration

Add a `Kafka` section to `appsettings.json`:

```json
"Kafka": {
  "Host": "127.0.0.1",
  "Port": "9092"
}
```

---

## 🚀 Quick Start

Register the producer and the typed consumer:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterTopic = "orders.dlq";
});
```

The options block is optional. This registration is enough:

```csharp
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders");
```

Send a message by injecting `IKafkaProducer`:

```csharp
public class OrdersController : ControllerBase
{
    private readonly IKafkaProducer _kafka;

    public OrdersController(IKafkaProducer kafka)
    {
        _kafka = kafka;
    }

    [HttpPost]
    public async Task<IActionResult> Send(DispatchNote note)
    {
        await _kafka.PublishAsync("orders", note);
        return Ok();
    }
}
```

---

## Typed Consumers

Inherit `KafkaConsumerBase<TMessage>` and implement `HandleAsync`. The message arrives already deserialized.

```csharp
using Chd.Kafka;

public class OrderKafkaConsumer : KafkaConsumerBase<DispatchNote>
{
    private readonly AppDbContext _db;

    public OrderKafkaConsumer(AppDbContext db)
    {
        _db = db;
    }

    public override async Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        _db.Notes.Add(new NoteEntity { Text = message.Text });
        await _db.SaveChangesAsync(ct);
    }
}
```

Each message is handled in its own DI scope. Scoped services such as `DbContext` can be injected in the constructor and are disposed after the message is handled.

If `HandleAsync` throws, the retry and dead-letter settings decide what happens next.

---

## Retry and Dead-Letter Topic

Pass an options callback to `AddKafkaConsumer` to change retries and the dead-letter topic.

```csharp
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterTopic = "orders.dlq";
    opt.RetryDelay = TimeSpan.FromMilliseconds(200);
    opt.GroupId = "orders-consumer";
});
```

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxRetries` | `3` | Total number of handler attempts for one message, including the first attempt. |
| `DeadLetterTopic` | `null` | Topic that receives a message after all attempts fail. Setting it turns dead-letter publishing on. |
| `EnableDeadLetter` | `false` | When `true` and `DeadLetterTopic` is empty, failed messages go to `{topic}.dlq`. |
| `RetryDelay` | `200 ms` | Wait time between attempts. |
| `GroupId` | full name of the consumer type | Kafka consumer group id. |

The offset is committed after the message is handled successfully, or after it is written to the dead-letter topic. If the dead-letter publish fails, the same message is tried again.

---

## Producing Messages

`IKafkaProducer` chooses the message type on each call, so one producer can publish every message type:

```csharp
await _kafka.PublishAsync("orders", note);
await _kafka.PublishAsync("invoices", invoice);
```

`MessageProducer` is also available and offers both the synchronous `Produce` method and `PublishAsync`:

```csharp
_messageProducer.Produce("orders", note);
await _messageProducer.PublishAsync("orders", note);
```

---

## Usage Without Dependency Injection

Console apps and projects without a DI container can publish with `KafkaUtils` or `KafkaProducer`.

```csharp
// Uses the Kafka section of appsettings.json
await KafkaUtils.PublishAsync("orders", note);

// Or set the connection in code
KafkaUtils.SetKafkaConfig("127.0.0.1", 9092);
await KafkaUtils.PublishAsync("orders", note);
```

```csharp
using var producer = new KafkaProducer("127.0.0.1:9092");
await producer.PublishAsync("orders", note);
```

---

## String Consumers

`ConsumerServiceBase` delivers the raw message text and runs as a hosted service:

```csharp
using Chd.Kafka;
using Confluent.Kafka;

public class EmailMessageConsumer : ConsumerServiceBase
{
    public override void OnMessageDelivered(string message)
    {
        // handle the message text
    }

    public override void OnErrorOccured(Error error)
    {
        // handle the error
    }
}
```

```csharp
builder.Services.AddKafkaConsumer<EmailMessageConsumer>("topic1");
builder.Services.AddKafkaConsumer<NotificationConsumer>("topic2");
```

---

## API Reference

**Producer**
- `services.AddKafkaProducer()`
- `Task IKafkaProducer.PublishAsync<T>(string topic, T message, CancellationToken ct = default)`
- `Task IKafkaProducer.ProduceAsync<T>(string topic, T message, CancellationToken ct = default)`
- `void MessageProducer.Produce(string topic, object message)`
- `Task MessageProducer.PublishAsync<T>(string topic, T message, CancellationToken ct = default)`
- `Task MessageProducer.ProduceAsync<T>(string topic, T message, CancellationToken ct = default)`

**Typed consumer**
- `services.AddKafkaConsumer<TConsumer, TMessage>(string topic, Action<KafkaConsumerOptions>? configure = null)`
- `KafkaConsumerBase<TMessage>.HandleAsync(TMessage message, CancellationToken ct)`

**String consumer**
- `services.AddKafkaConsumer<T>(string topic)` where `T : ConsumerServiceBase`
- `ConsumerServiceBase.OnMessageDelivered(string message)`
- `ConsumerServiceBase.OnErrorOccured(Error error)`

**Without dependency injection**
- `KafkaUtils.SetKafkaConfig(string host, int port)`
- `KafkaUtils.PublishAsync<T>(string topic, T message, CancellationToken ct = default)`
- `KafkaUtils.ProduceAsync<T>(string topic, T message, CancellationToken ct = default)`
- `new KafkaProducer(string? bootstrapServers = null)`

---

## Tutorials

Runnable examples are in [mehmet-yoldas/Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

---

## ✍️ Authors

- Mehmet Yoldaş ([mehmet-yoldas](https://github.com/mehmet-yoldas))

See all packages on [NuGet](https://www.nuget.org/profiles/mehmetyoldas).

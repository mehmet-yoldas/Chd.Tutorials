# Chd.MQ Reference

Detailed reference for [Chd.MQ](https://www.nuget.org/packages/Chd.MQ/).

## Contents

- [🧐 About](#-about)
- [Features](#features)
- [📦 Installation](#-installation)
- [Configuration](#configuration)
- [🚀 Quick Start](#-quick-start)
- [Typed Consumers](#typed-consumers)
- [Retry and Dead-Letter Queue](#retry-and-dead-letter-queue)
- [Producing Messages](#producing-messages)
- [Usage Without Dependency Injection](#usage-without-dependency-injection)
- [Consumers Based on ConsumerBase](#consumers-based-on-consumerbase)
- [API Reference](#api-reference)
- [Tutorials](#tutorials)
- [✍️ Authors](#-authors)

---


## 🧐 About

**Chd.MQ** is a .NET helper library for RabbitMQ. It handles the connection, the consumer background service, JSON serialization, retries, acknowledgements, and dead-letter publishing, so a producer and a typed consumer are each registered with one line.

It is built on [RabbitMQ.Client](https://www.nuget.org/packages/RabbitMQ.Client).

---

## Features

- One-line producer registration: `AddMQProducer()`
- One-line typed consumer registration: `AddMQConsumer<TConsumer, TMessage>(queue)`
- The RabbitMQ connection is registered automatically with the producer and the typed consumer
- Typed consumers receive the deserialized message in `HandleAsync`
- A new DI scope for every message, so consumers can take `DbContext`, `ILogger`, and other services in the constructor
- Automatic retry and dead-letter queue support, with ack and nack handled by the library
- Connection retry while RabbitMQ is starting or temporarily unavailable
- `CancellationToken` support for sending and consuming
- Sending without dependency injection through `MQUtils`
- Typed consumers with `ConsumerBase<T>`
- Configuration from `appsettings.json`
- .NET 8 and .NET 10

---

## 📦 Installation

Install the package with the .NET CLI.

```bash
dotnet add package Chd.MQ --version 10.1.3
```

---

## Configuration

Add an `MQ` section to `appsettings.json`:

```json
"MQ": {
  "Host": "localhost",
  "UserName": "guest",
  "Password": "guest",
  "Port": "5672"
}
```

---

## 🚀 Quick Start

Register the producer and the typed consumer:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMQProducer();
builder.Services.AddMQConsumer<OrderQueueConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "orders.dlq";
});
```

The options block is optional. This registration is enough:

```csharp
builder.Services.AddMQConsumer<OrderQueueConsumer, DispatchNote>("orders");
```

Send a message by injecting `IMQProducer`:

```csharp
public class OrdersController : ControllerBase
{
    private readonly IMQProducer _rabbit;

    public OrdersController(IMQProducer rabbit)
    {
        _rabbit = rabbit;
    }

    [HttpPost]
    public async Task<IActionResult> Send(DispatchNote note)
    {
        await _rabbit.PublishAsync("orders", note);
        return Ok();
    }
}
```

---

## Typed Consumers

Inherit `MQConsumerBase<TMessage>` and implement `HandleAsync`. The message arrives already deserialized.

```csharp
using Chd.MQ;

public class OrderQueueConsumer : MQConsumerBase<DispatchNote>
{
    private readonly AppDbContext _db;

    public OrderQueueConsumer(AppDbContext db)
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

The library starts the consumer as a hosted service, keeps retrying the connection until RabbitMQ is available, and closes the connection when the application stops.

A message is acknowledged after `HandleAsync` completes successfully. If `HandleAsync` throws, the retry and dead-letter settings decide what happens next.

---

## Retry and Dead-Letter Queue

Pass an options callback to `AddMQConsumer` to change retries and the dead-letter queue.

```csharp
builder.Services.AddMQConsumer<OrderQueueConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "orders.dlq";
    opt.RetryDelay = TimeSpan.FromMilliseconds(200);
});
```

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxRetries` | `3` | Total number of handler attempts for one message, including the first attempt. |
| `DeadLetterQueue` | `null` | Queue that receives a message after all attempts fail. Setting it turns dead-letter publishing on. |
| `EnableDeadLetter` | `false` | When `true` and `DeadLetterQueue` is empty, failed messages go to `{queue}.dlq`. |
| `RetryDelay` | `200 ms` | Wait time between attempts. |

When a dead-letter queue is configured, the failed message is published there and the original delivery is acknowledged. When no dead-letter queue is configured, the failed message is rejected without requeue. If the application stops while a message is being handled, the message is requeued.

---

## Producing Messages

`IMQProducer` chooses the message type on each call, so one producer can send every message type:

```csharp
await _rabbit.PublishAsync("orders", note);
await _rabbit.PublishAsync("invoices", invoice);
```

`Producer<T>` is also available:

```csharp
builder.Services.AddMQ();
builder.Services.AddMQProducer<DispatchNote>();
```

```csharp
_producer.SendMessage(note, false, queueName: "orders");
```

---

## Usage Without Dependency Injection

Console apps and projects without a DI container can send with `MQUtils`.

```csharp
MQUtils.SetRabitMQConfig(Password: "guest", UserName: "guest", Host: "localhost", Port: 5672);

await MQUtils.PublishAsync("orders", note);

// Sends to the "default" queue
var result = MQUtils.Send(note);
```

---

## Consumers Based on ConsumerBase

`ConsumerBase<T>` delivers a typed message to `ReceiveAction`:

```csharp
public class SampleConsumerService : ConsumerBase<SampleClass>
{
    public SampleConsumerService(ConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    protected override string QueueName => "orders";

    public override Task ReceiveAction(SampleClass? message)
    {
        // handle the message
        return Task.CompletedTask;
    }
}
```

Register the connection with `builder.Services.AddMQ()` and create the consumer from a hosted service.

---

## API Reference

**Producer**
- `services.AddMQProducer()`
- `Task IMQProducer.PublishAsync<T>(string queue, T message, CancellationToken ct = default)`
- `Task IMQProducer.SendAsync<T>(string queue, T message, CancellationToken ct = default)`
- `services.AddMQ()`
- `services.AddMQProducer<T>()`
- `Producer<T>.SendMessage(...)`

**Typed consumer**
- `services.AddMQConsumer<TConsumer, TMessage>(string queue, Action<MQConsumerOptions>? configure = null)`
- `MQConsumerBase<TMessage>.HandleAsync(TMessage message, CancellationToken ct)`

**ConsumerBase**
- `ConsumerBase<T>.ReceiveAction(T? message)`

**Without dependency injection**
- `MQUtils.SetRabitMQConfig(string Password, string UserName, string Host, int Port = 5672)`
- `MQUtils.PublishAsync<T>(string queue, T message, CancellationToken ct = default)`
- `MQUtils.SendAsync<T>(string queue, T message, CancellationToken ct = default)`
- `MQUtils.Send<T>(T container)`

---

## Tutorials

Runnable examples are in [mehmet-yoldas/Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

---

## ✍️ Authors

- [Mehmet Yoldaş](https://www.linkedin.com/in/mehmet-yoldas/)

See all packages on [NuGet](https://www.nuget.org/profiles/mehmetyoldas).

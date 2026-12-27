# MessageBrokers

This demo shows [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) moving follow-up work out of the HTTP request. The API publishes a note to a Kafka topic, to a named RabbitMQ queue, or to the default queue, and returns immediately. A typed Kafka consumer and typed RabbitMQ consumers receive the note, and each column fills only when its consumer has it. The screen requires no login.

[Türkçe](README.tr.md)

## Open it

Start Docker Desktop, run `Chd.Demo.Launcher`, and choose **6**.

| What | Address |
|---|---|
| MessageBrokers | http://localhost:3353 |
| API | http://localhost:3352 |
| Kafka | localhost:3343 |
| RabbitMQ | localhost:3344 |
| RabbitMQ management | http://localhost:3345 |

RabbitMQ user `rabbitadmin`, password `rabbitadmin`. Kafka has no user. Topic and queue `orders`. `MQUtils.SendAsync` sends to the queue `default`.

`Program.cs` calls `AddKafkaProducer`, `AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", ...)`, `AddMQProducer`, and `AddMQConsumer<..., DispatchNote>(...)`. Those calls read the `Kafka` and `MQ` sections in `appsettings.json` from the API project directory.

## What the screen runs

| Call | What runs |
|---|---|
| IKafkaProducer.ProduceAsync | `IKafkaProducer.ProduceAsync("orders", note)`. `OrderKafkaConsumer.HandleAsync` adds it to the list |
| IMQProducer.SendAsync | `IMQProducer.SendAsync("orders", note)`. `OrderQueueConsumer.HandleAsync` adds it to the list |
| MQUtils.SendAsync | `MQUtils.SendAsync("default", note)`, without dependency injection. `DefaultQueueConsumer.HandleAsync` adds it to the list |

## Run it yourself

```bash
docker compose -f MessageBrokers/Chd.Dispatch.Api/docker-compose.yml up -d
cd MessageBrokers/Chd.Dispatch.Api
dotnet run --urls http://localhost:3352
```

In another terminal:

```bash
npm run dev --prefix MessageBrokers/chd.dispatch.web
```

`AddKafkaProducer` and `AddMQProducer` read `appsettings.json` from the current directory, so run the API from `MessageBrokers/Chd.Dispatch.Api`. Visual Studio and the launcher already do that.

## Libraries used in this demo

The API project references two Chd packages, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). Each has its own subsection below.

Both packages are set up the same way: one producer registration, and one consumer registration per topic or queue. The library runs each consumer as a hosted service, deserializes the message, and opens a new DI scope for every message.

### Chd.Kafka in this demo

**Where it is wired.** `Program.cs` registers one producer and one typed consumer for the topic `orders`:

```csharp
builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterTopic = "orders.dlq";
});
```

If `HandleAsync` throws, the message is tried up to 3 times. If it still fails, it is published to the topic `orders.dlq`.

The connection comes from the `Kafka` section of `appsettings.json`:

```json
"Kafka": { "Host": "localhost", "Port": 3343, "Topic": "orders" }
```

**What it does here.** The producer is injected into `DispatchController` as `IKafkaProducer`. When the screen picks **IKafkaProducer.ProduceAsync**, the controller publishes the note and returns at once, without waiting for any consumer:

```csharp
note.Bus = "orders";
await kafka.ProduceAsync("orders", note, ct);
return Ok(new { call = "IKafkaProducer.ProduceAsync" });
```

The consumer is `OrderKafkaConsumer` in `Services/OrderKafkaConsumer.cs`. It derives from `KafkaConsumerBase<DispatchNote>` and overrides `HandleAsync`, which receives the note already deserialized. The demo adds it to the list that the screen shows. `ILogger<OrderKafkaConsumer>` is injected in the constructor from the per-message DI scope.

```csharp
public class OrderKafkaConsumer(ILogger<OrderKafkaConsumer> logger) : KafkaConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        logger.LogInformation("Kafka note received: {Text}", message.Text);
        DispatchInbox.Add("Kafka", "IKafkaProducer.ProduceAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}
```

**See it working.** Run menu **6**, type a note, choose **IKafkaProducer.ProduceAsync**, and send it. The Kafka column shows the text with the label `IKafkaProducer.ProduceAsync → HandleAsync`. The topic is visible in the Kafka container on port 3343.

### Chd.MQ in this demo

**Where it is wired.** `Program.cs` registers one producer and one typed consumer for each queue, `orders` and `default`:

```csharp
builder.Services.AddMQProducer();
builder.Services.AddMQConsumer<OrderQueueConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "orders.dlq";
});
builder.Services.AddMQConsumer<DefaultQueueConsumer, DispatchNote>("default", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "default.dlq";
});
```

If `HandleAsync` throws, the message is tried up to 3 times. If it still fails, it is moved to the queue `orders.dlq` or `default.dlq`. The library starts the consumers itself and waits for RabbitMQ to become available, so the API can start before the broker is ready.

The connection comes from the `MQ` section of `appsettings.json` (host, port 3344, user and password `rabbitadmin`).

**What it does here.** Two producer calls are used, both from `DispatchController`. `IMQProducer` is injected, and `MQUtils.SendAsync` works without dependency injection:

```csharp
// IMQProducer.SendAsync: injected producer, named queue "orders"
await rabbit.SendAsync("orders", note, ct);

// MQUtils.SendAsync: static helper, queue "default"
await MQUtils.SendAsync("default", note, ct);
```

Each queue has a typed consumer in `Services/OrderQueueConsumer.cs`. A consumer derives from `MQConsumerBase<DispatchNote>` and handles the deserialized message in `HandleAsync`:

```csharp
public class OrderQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "IMQProducer.SendAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}
```

`DefaultQueueConsumer` is the same class for the queue `default`.

**See it working.** Run menu **6** and send a note with **IMQProducer.SendAsync** (queue `orders`) or **MQUtils.SendAsync** (queue `default`). The RabbitMQ column fills with `IMQProducer.SendAsync → HandleAsync` or `MQUtils.SendAsync → HandleAsync`. In the RabbitMQ management page (http://localhost:3345) the queues `orders` and `default` are listed.

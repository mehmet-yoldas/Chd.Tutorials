# MessageBrokers

This demo shows [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) moving follow-up work out of the HTTP request. The API publishes a note to a Kafka topic, to a named RabbitMQ queue, or to the default queue, and returns immediately. A hosted Kafka consumer and a typed RabbitMQ consumer receive the note, and each column fills only when its consumer has it. The screen requires no login.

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

RabbitMQ user `rabbitadmin`, password `rabbitadmin`. Kafka has no user. Topic and queue `orders`. `MQUtils.Send` uses the queue `default`.

`Program.cs` calls `AddKafkaProducer`, `AddKafkaConsumer<OrderKafkaConsumer>("orders")`, `AddMQ`, and `AddMQProducer<DispatchNote>`. Those calls read the `Kafka` and `MQ` sections in `appsettings.json` from the API project directory.

## What the screen runs

| Call | What runs |
|---|---|
| MessageProducer.Produce | `MessageProducer.Produce("orders", note)`. `OrderKafkaConsumer.OnMessageDelivered` adds it to the list |
| Producer.SendMessage | `Producer<DispatchNote>.SendMessage(note, false, "orders")`. `OrderQueueConsumer.ReceiveAction` adds it to the list |
| MQUtils.Send | `MQUtils.Send(note)` on the `default` queue. `DefaultQueueConsumer.ReceiveAction` adds it to the list |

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

`AddKafkaProducer` and `AddMQ` read `appsettings.json` from the current directory, so run the API from `MessageBrokers/Chd.Dispatch.Api`. Visual Studio and the launcher already do that.

## Libraries used in this demo

The API project references two Chd packages, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). Each has its own subsection below.

### Chd.Kafka in this demo

**Where it is wired.** `Program.cs` registers one producer and one hosted consumer for the topic `orders`:

```csharp
builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer>("orders");
```

The connection comes from the `Kafka` section of `appsettings.json`:

```json
"Kafka": { "Host": "localhost", "Port": 3343, "Topic": "orders" }
```

**What it does here.** The producer is injected into `DispatchController` as `MessageProducer`. When the screen picks **MessageProducer.Produce**, the controller publishes the note and returns at once, without waiting for any consumer:

```csharp
note.Bus = "orders";
_kafka.Produce("orders", note);
return Ok(new { call = "MessageProducer.Produce" });
```

The consumer is `OrderKafkaConsumer` in `Services/OrderKafkaConsumer.cs`. It derives from `ConsumerServiceBase` and overrides `OnMessageDelivered`, which receives the message text. The demo deserializes it and adds it to the list that the screen shows. `OnErrorOccured` is overridden but empty.

```csharp
public class OrderKafkaConsumer : ConsumerServiceBase
{
    public override void OnMessageDelivered(string message)
    {
        var note = JsonConvert.DeserializeObject<DispatchNote>(message);
        DispatchInbox.Add("Kafka", "MessageProducer.Produce → OnMessageDelivered", note?.Text ?? message);
    }
}
```

**See it working.** Run menu **6**, type a note, choose **MessageProducer.Produce**, and send it. The Kafka column shows the text with the label `MessageProducer.Produce → OnMessageDelivered`. The topic is visible in the Kafka container on port 3343.

### Chd.MQ in this demo

**Where it is wired.** `Program.cs` registers the RabbitMQ connection, a typed producer for `DispatchNote`, and a hosted service that starts the consumers:

```csharp
builder.Services.AddMQ();
builder.Services.AddMQProducer<DispatchNote>();
builder.Services.AddHostedService<RabbitConsumers>();
```

The connection comes from the `MQ` section of `appsettings.json` (host, port 3344, user and password `rabbitadmin`).

**What it does here.** Two producer calls are used, both from `DispatchController`:

```csharp
// Producer.SendMessage: typed producer, named queue "orders"
if (!_rabbit.SendMessage(note, false, "orders"))
    return StatusCode(StatusCodes.Status503ServiceUnavailable, "Producer.SendMessage returned false.");

// MQUtils.Send: static helper, queue "default"
var result = MQUtils.Send(note);
if (!result.Succeded)
    return StatusCode(StatusCodes.Status503ServiceUnavailable, "MQUtils.Send returned Succeded false.");
```

Each queue has a typed consumer in `Services/RabbitConsumers.cs`. A consumer derives from `ConsumerBase<DispatchNote>`, names its queue, and handles the message in `ReceiveAction`:

```csharp
public class OrderQueueConsumer : ConsumerBase<DispatchNote>
{
    public OrderQueueConsumer(RabbitMQ.Client.ConnectionFactory connectionFactory) : base(connectionFactory) { }

    protected override string QueueName => "orders";

    public override Task ReceiveAction(DispatchNote? message)
    {
        DispatchInbox.Add("RabbitMQ", "Producer.SendMessage → ReceiveAction", message?.Text ?? "");
        return Task.CompletedTask;
    }
}
```

`DefaultQueueConsumer` is the same class for the queue `default`. The `RabbitConsumers` hosted service creates both with `MQUtils.GetConnection()` and retries every 2 seconds until both report `Status`, so the API can start before RabbitMQ is ready.

**See it working.** Run menu **6** and send a note with **Producer.SendMessage** (queue `orders`) or **MQUtils.Send** (queue `default`). The RabbitMQ column fills with `Producer.SendMessage → ReceiveAction` or `MQUtils.Send → ReceiveAction`. In the RabbitMQ management page (http://localhost:3345) the queues `orders` and `default` are listed.

# MessageBrokers

This demo shows [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) moving follow-up work out of the HTTP request. The API publishes a note to a Kafka topic, to a named RabbitMQ queue, or to the default queue, and returns immediately. A hosted Kafka consumer and a typed RabbitMQ consumer receive the note, and each column fills only when its consumer has it. The screen requires no login.

[Türkçe](README.tr.md)

## Open it

Start Docker Desktop, run `Chd.Demo.Launcher`, and choose **6**.

| What | Address |
|---|---|
| MessageBrokers | http://localhost:3353 |
| API | http://localhost:3352 |
| Kafka | localhost:9094 |
| RabbitMQ | localhost:5673 |
| RabbitMQ management | http://localhost:15673 |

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

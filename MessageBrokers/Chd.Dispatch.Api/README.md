# Dispatch

A Chd.Kafka and Chd.MQ demo. One screen sends a note and shows it again when the consumer receives it. The screen has no login.

English readers of the repository README continue here. The Turkish page is [README.tr.md](README.tr.md).

## Open it

Start Docker Desktop, run `Chd.Demo.Launcher`, and choose **6**.

| What | Address |
|---|---|
| Dispatch | http://localhost:3353 |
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
docker compose -f Messaging/Chd.Dispatch.Api/docker-compose.yml up -d
cd Messaging/Chd.Dispatch.Api
dotnet run --urls http://localhost:3352
```

In another terminal:

```bash
npm run dev --prefix Messaging/chd.dispatch.web
```

`AddKafkaProducer` and `AddMQ` read `appsettings.json` from the current directory, so run the API from `Messaging/Chd.Dispatch.Api`. Visual Studio and the launcher already do that.

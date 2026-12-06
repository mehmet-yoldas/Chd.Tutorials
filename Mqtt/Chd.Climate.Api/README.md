# Climate sensor

This demo shows [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) carrying sensor readings without a separate broker. A simulated room sensor publishes temperature and humidity on a timer. The API hosts the MQTT broker and subscribes to the sensor topic, and the screen draws each reading that arrives: on a thermometer and a humidity drop, and as the sentence *Measured temperature … Humidity …*, with the raw message underneath.

The sensor sends every 5 seconds. Change the number next to **Send every** and press **Apply**; the next reading follows the new interval. Allowed values are 1 to 60 seconds.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Demo.Launcher` and choose **9**. Docker is not required.

| What | Address |
|---|---|
| Climate sensor | http://localhost:3359 |
| API | http://localhost:3358 |
| MQTT broker | localhost:3360 (`sensor` / `sensor`) |

## What the sensor sends

Each reading is a small JSON message on the topic `sensors/room`:

| Field | Value |
|---|---|
| `temperature` | 30 minus a random whole number from 0 through 5, so 25–30 °C |
| `humidity` | 50 minus a random whole number from 0 through 5, so 45–50% |
| `sentAt` | The moment the sensor published |

## What the screen runs

**The broker and the subscriber** start with the API, from the `MQTT` section of `appsettings.json`:

```csharp
builder.Services.AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room");
```

`ClimateHandler` is created with that topic and receives every message:

```csharp
protected override Task ApplicationMessageReceivedAsync(string message)
{
    ClimateBoard.Shared.Accept(message);
    return Task.CompletedTask;
}
```

The screen polls `GET /api/climate` and renders the latest message. Nothing on the page is invented locally: the thermometer, the drop, the sentence, and the incoming JSON are that message.

**The sensor** connects with the same host, port, and credentials, then publishes:

```csharp
await client.ConnectAsync(options);
await client.PublishAsync(new MqttApplicationMessageBuilder()
    .WithTopic("sensors/room")
    .WithPayload(payload)
    .Build());
```

`MQTTUtils.SendMessage` performs this connect and publish and returns immediately. The simulator waits for each step, so a reading leaves only after the broker has accepted the sensor.

**Apply** calls `PUT /api/climate/interval` with `{ "seconds": 2 }`. The wait currently in progress ends, and the following readings use the new interval.

## Run it yourself

```bash
cd Mqtt/Chd.Climate.Api
dotnet run --urls http://localhost:3358
```

In another terminal:

```bash
npm run dev --prefix Mqtt/chd.climate.web
```

`AddMQTTServer` reads `appsettings.json` from the current directory, so run the API from `Mqtt/Chd.Climate.Api`. Visual Studio and the launcher already do that.

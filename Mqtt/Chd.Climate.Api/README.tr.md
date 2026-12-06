# İklim sensörü

Bu demo, [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) ile ayrı bir broker kurmadan sensör okuması taşır. Simüle edilmiş bir oda sensörü, sıcaklık ve nemi belirli aralıklarla yayınlar. API, MQTT broker'ını kendi içinde çalıştırır ve sensör konusuna abone olur. Ekran, gelen her okumayı bir termometre ve bir nem damlasının üzerine çizer; altına *Measured temperature … Humidity …* cümlesini ve ham mesajı yazar.

Sensör 5 saniyede bir gönderir. **Send every** yanındaki sayıyı değiştirip **Apply** düğmesine basın; sonraki okuma yeni aralıkla gelir. Geçerli değerler 1 ile 60 saniye arasındadır.

[English](README.md)

## Açılış

`Chd.Demo.Launcher` çalıştırın ve **9** seçin. Docker gerekmez.

| Ne | Adres |
|---|---|
| İklim sensörü | http://localhost:3359 |
| API | http://localhost:3358 |
| MQTT broker | localhost:3360 (`sensor` / `sensor`) |

## Sensör ne gönderir

Her okuma, `sensors/room` konusunda küçük bir JSON mesajıdır:

| Alan | Değer |
|---|---|
| `temperature` | 30 eksi 0 ile 5 arasında rastgele bir tam sayı, yani 25–30 °C |
| `humidity` | 50 eksi 0 ile 5 arasında rastgele bir tam sayı, yani %45–50 |
| `sentAt` | Sensörün yayınladığı an |

## Ekranda çalışan çağrılar

**Broker ve abone**, API ile birlikte, `appsettings.json` içindeki `MQTT` bölümünden başlar:

```csharp
builder.Services.AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room");
```

`ClimateHandler` bu konuyla oluşturulur ve her mesajı alır:

```csharp
protected override Task ApplicationMessageReceivedAsync(string message)
{
    ClimateBoard.Shared.Accept(message);
    return Task.CompletedTask;
}
```

Ekran `GET /api/climate` ile sorar ve son mesajı çizer. Sayfadaki hiçbir değer yerelde uydurulmaz: termometre, damla, cümle ve gelen JSON o mesajdır.

**Sensör**, aynı adres, port ve kimlik bilgisiyle bağlanır, ardından yayınlar:

```csharp
await client.ConnectAsync(options);
await client.PublishAsync(new MqttApplicationMessageBuilder()
    .WithTopic("sensors/room")
    .WithPayload(payload)
    .Build());
```

`MQTTUtils.SendMessage` bu bağlantıyı ve yayını başlatır ve hemen döner. Simülatör her adımı bekler; okuma, broker sensörü kabul ettikten sonra yola çıkar.

**Apply**, `PUT /api/climate/interval` adresine `{ "seconds": 2 }` gönderir. Sürmekte olan bekleme biter, sonraki okumalar yeni aralıkla gelir.

## Kendiniz çalıştırın

```bash
cd Mqtt/Chd.Climate.Api
dotnet run --urls http://localhost:3358
```

Başka bir terminalde:

```bash
npm run dev --prefix Mqtt/chd.climate.web
```

`AddMQTTServer`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `Mqtt/Chd.Climate.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar.

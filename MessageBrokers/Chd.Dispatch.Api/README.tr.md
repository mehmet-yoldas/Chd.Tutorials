# MessageBrokers

Bu demo, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile takip işlerinin HTTP isteğinden çıkarılmasını gösterir. API notu Kafka topic'ine, adlandırılmış bir RabbitMQ kuyruğuna ya da varsayılan kuyruğa bırakır ve hemen cevap verir. Notu arka planda çalışan Kafka tüketicisi ve tipli RabbitMQ tüketicisi alır; her sütun, kendi tüketicisi notu aldığında dolar. Ekran giriş gerektirmez.

[English](README.md)

## Aç

Docker Desktop'ı başlatın, `Chd.Demo.Launcher`'ı çalıştırın ve **6**'yı seçin.

| Ne | Adres |
|---|---|
| MessageBrokers | http://localhost:3353 |
| API | http://localhost:3352 |
| Kafka | localhost:3343 |
| RabbitMQ | localhost:3344 |
| RabbitMQ yönetim | http://localhost:3345 |

RabbitMQ kullanıcısı `rabbitadmin`, şifre `rabbitadmin`. Kafka'da kullanıcı yoktur. Topic ve kuyruk `orders`. `MQUtils.Send` `default` kuyruğunu kullanır.

`Program.cs` `AddKafkaProducer`, `AddKafkaConsumer<OrderKafkaConsumer>("orders")`, `AddMQ` ve `AddMQProducer<DispatchNote>` çağırır. Bu çağrılar API proje klasöründeki `appsettings.json` içindeki `Kafka` ve `MQ` bölümlerini okur.

## Ekranın çalıştırdığı çağrılar

| Çağrı | Ne çalışır |
|---|---|
| MessageProducer.Produce | `MessageProducer.Produce("orders", note)`. `OrderKafkaConsumer.OnMessageDelivered` notu listeye ekler |
| Producer.SendMessage | `Producer<DispatchNote>.SendMessage(note, false, "orders")`. `OrderQueueConsumer.ReceiveAction` notu listeye ekler |
| MQUtils.Send | `MQUtils.Send(note)`, kuyruk `default`. `DefaultQueueConsumer.ReceiveAction` notu listeye ekler |

## Kendiniz çalıştırın

```bash
docker compose -f MessageBrokers/Chd.Dispatch.Api/docker-compose.yml up -d
cd MessageBrokers/Chd.Dispatch.Api
dotnet run --urls http://localhost:3352
```

Başka bir terminalde:

```bash
npm run dev --prefix MessageBrokers/chd.dispatch.web
```

`AddKafkaProducer` ve `AddMQ`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `MessageBrokers/Chd.Dispatch.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar.

## Bu demoda kullanılan kütüphaneler

API projesi iki Chd paketine başvurur: [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). Her birinin aşağıda kendi alt bölümü vardır.

### Bu demoda Chd.Kafka

**Nerede bağlanıyor?** `Program.cs`, `orders` topic'i için bir üretici ve arka planda çalışan bir tüketici kaydeder:

```csharp
builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer>("orders");
```

Bağlantı bilgisi `appsettings.json` içindeki `Kafka` bölümünden gelir:

```json
"Kafka": { "Host": "localhost", "Port": 3343, "Topic": "orders" }
```

**Bu demoda ne yapıyor?** Üretici, `DispatchController` içine `MessageProducer` olarak enjekte edilir. Ekranda **MessageProducer.Produce** seçildiğinde controller notu yayımlar ve hiçbir tüketiciyi beklemeden hemen cevap verir:

```csharp
note.Bus = "orders";
_kafka.Produce("orders", note);
return Ok(new { call = "MessageProducer.Produce" });
```

Tüketici, `Services/OrderKafkaConsumer.cs` içindeki `OrderKafkaConsumer` sınıfıdır. `ConsumerServiceBase`'den türer ve mesaj metnini alan `OnMessageDelivered` metodunu ezer. Demo mesajı nesneye çevirir ve ekranın gösterdiği listeye ekler. `OnErrorOccured` ezilmiş ama boştur.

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

**Çalışırken görmek için.** Menü **6**'yı çalıştırın, bir not yazın, **MessageProducer.Produce**'u seçip gönderin. Kafka sütununda metin `MessageProducer.Produce → OnMessageDelivered` etiketiyle görünür. Topic, 3343 numaralı portta çalışan Kafka konteynerindedir.

### Bu demoda Chd.MQ

**Nerede bağlanıyor?** `Program.cs`, RabbitMQ bağlantısını, `DispatchNote` için tipli bir üreticiyi ve tüketicileri başlatan bir arka plan servisini kaydeder:

```csharp
builder.Services.AddMQ();
builder.Services.AddMQProducer<DispatchNote>();
builder.Services.AddHostedService<RabbitConsumers>();
```

Bağlantı bilgisi `appsettings.json` içindeki `MQ` bölümünden gelir (sunucu, port 3344, kullanıcı ve şifre `rabbitadmin`).

**Bu demoda ne yapıyor?** `DispatchController` iki üretici çağrısı kullanır:

```csharp
// Producer.SendMessage: tipli üretici, "orders" adlı kuyruk
if (!_rabbit.SendMessage(note, false, "orders"))
    return StatusCode(StatusCodes.Status503ServiceUnavailable, "Producer.SendMessage returned false.");

// MQUtils.Send: statik yardımcı, "default" kuyruğu
var result = MQUtils.Send(note);
if (!result.Succeded)
    return StatusCode(StatusCodes.Status503ServiceUnavailable, "MQUtils.Send returned Succeded false.");
```

Her kuyruğun `Services/RabbitConsumers.cs` içinde tipli bir tüketicisi vardır. Tüketici `ConsumerBase<DispatchNote>`'dan türer, kuyruk adını söyler ve mesajı `ReceiveAction` içinde işler:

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

`DefaultQueueConsumer` aynı sınıftır ve `default` kuyruğunu dinler. `RabbitConsumers` arka plan servisi ikisini de `MQUtils.GetConnection()` ile oluşturur ve ikisi de `Status` bildirene kadar 2 saniyede bir yeniden dener; böylece API, RabbitMQ hazır olmadan da açılabilir.

**Çalışırken görmek için.** Menü **6**'yı çalıştırın ve bir notu **Producer.SendMessage** (kuyruk `orders`) ya da **MQUtils.Send** (kuyruk `default`) ile gönderin. RabbitMQ sütunu `Producer.SendMessage → ReceiveAction` ya da `MQUtils.Send → ReceiveAction` etiketiyle dolar. RabbitMQ yönetim sayfasında (http://localhost:3345) `orders` ve `default` kuyrukları listelenir.

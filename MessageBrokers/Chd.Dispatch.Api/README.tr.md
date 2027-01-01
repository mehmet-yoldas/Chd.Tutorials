# MessageBrokers

Bu demo, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile takip işlerinin HTTP isteğinden çıkarılmasını gösterir. API notu Kafka topic'ine, adlandırılmış bir RabbitMQ kuyruğuna ya da varsayılan kuyruğa bırakır ve hemen cevap verir. Notu tipli Kafka consumer'ı ve tipli RabbitMQ consumer'ları alır; her sütun, kendi consumer'ı notu aldığında dolar. Ekran giriş gerektirmez.

[English](README.md)

## Aç

Docker Desktop'ı başlatın, `Chd.Tutorials.Launcher`'ı çalıştırın ve **6**'yı seçin.

| Ne | Adres |
|---|---|
| MessageBrokers | http://localhost:3353 |
| API | http://localhost:3352 |
| Kafka | localhost:3343 |
| RabbitMQ | localhost:3344 |
| RabbitMQ yönetim | http://localhost:3345 |

RabbitMQ kullanıcısı `rabbitadmin`, şifre `rabbitadmin`. Kafka'da kullanıcı yoktur. Topic ve kuyruk `orders`. `MQUtils.PublishAsync` `default` kuyruğuna gönderir.

`Program.cs` `AddKafkaProducer`, `AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", ...)`, `AddMQProducer` ve `AddMQConsumer<..., DispatchNote>(...)` çağırır. Bu çağrılar API proje klasöründeki `appsettings.json` içindeki `Kafka` ve `MQ` bölümlerini okur.

## Ekranın çalıştırdığı çağrılar

| Çağrı | Ne çalışır |
|---|---|
| IKafkaProducer.PublishAsync | `IKafkaProducer.PublishAsync("orders", note)`. `OrderKafkaConsumer.HandleAsync` notu listeye ekler |
| IMQProducer.PublishAsync | `IMQProducer.PublishAsync("orders", note)`. `OrderQueueConsumer.HandleAsync` notu listeye ekler |
| MQUtils.PublishAsync | `MQUtils.PublishAsync("default", note)`, dependency injection olmadan. `DefaultQueueConsumer.HandleAsync` notu listeye ekler |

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

`AddKafkaProducer` ve `AddMQProducer`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `MessageBrokers/Chd.Dispatch.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar.

## Bu demoda kullanılan kütüphaneler

API projesi iki Chd paketine başvurur: [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). Her birinin aşağıda kendi alt bölümü vardır.

İki paket de aynı şekilde kurulur: bir producer kaydı ve her topic ya da kuyruk için bir consumer kaydı. Kütüphane her consumer'ı arka plan servisi olarak çalıştırır, mesajı nesneye çevirir ve her mesaj için yeni bir DI scope açar.

### Bu demoda Chd.Kafka

**Nerede bağlanıyor?** `Program.cs`, `orders` topic'i için bir producer ve bir tipli consumer kaydeder:

```csharp
builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterTopic = "orders.dlq";
});
```

`HandleAsync` hata fırlatırsa mesaj en fazla 3 kez denenir. Yine başarısız olursa `orders.dlq` topic'ine gönderilir.

Bağlantı bilgisi `appsettings.json` içindeki `Kafka` bölümünden gelir:

```json
"Kafka": { "Host": "localhost", "Port": 3343, "Topic": "orders" }
```

**Bu demoda ne yapıyor?** Producer, `DispatchController` içine `IKafkaProducer` olarak enjekte edilir. Ekranda **IKafkaProducer.PublishAsync** seçildiğinde controller notu yayımlar ve hiçbir consumer'ı beklemeden hemen cevap verir:

```csharp
note.Bus = "orders";
await kafka.PublishAsync("orders", note, ct);
return Ok(new { call = "IKafkaProducer.PublishAsync" });
```

Consumer, `Services/OrderKafkaConsumer.cs` içindeki `OrderKafkaConsumer` sınıfıdır. `KafkaConsumerBase<DispatchNote>` sınıfından türer ve notu hazır nesne olarak alan `HandleAsync` metodunu yazar. Demo notu, ekranın gösterdiği listeye ekler. `ILogger<OrderKafkaConsumer>`, her mesaj için açılan DI scope'tan constructor'a enjekte edilir.

```csharp
public class OrderKafkaConsumer(ILogger<OrderKafkaConsumer> logger) : KafkaConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        logger.LogInformation("Kafka note received: {Text}", message.Text);
        DispatchInbox.Add("Kafka", "IKafkaProducer.PublishAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}
```

**Çalışırken görmek için.** Menü **6**'yı çalıştırın, bir not yazın, **IKafkaProducer.PublishAsync**'i seçip gönderin. Kafka sütununda metin `IKafkaProducer.PublishAsync → HandleAsync` etiketiyle görünür. Topic, 3343 numaralı portta çalışan Kafka konteynerindedir.

### Bu demoda Chd.MQ

**Nerede bağlanıyor?** `Program.cs`, bir producer ve `orders` ile `default` kuyruklarının her biri için bir tipli consumer kaydeder:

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

`HandleAsync` hata fırlatırsa mesaj en fazla 3 kez denenir. Yine başarısız olursa `orders.dlq` ya da `default.dlq` kuyruğuna taşınır. Consumer'ları kütüphane kendisi başlatır ve RabbitMQ hazır olana kadar bekler; böylece API, broker'dan önce de açılabilir.

Bağlantı bilgisi `appsettings.json` içindeki `MQ` bölümünden gelir (sunucu, port 3344, kullanıcı ve şifre `rabbitadmin`).

**Bu demoda ne yapıyor?** `DispatchController` iki producer çağrısı kullanır. `IMQProducer` enjekte edilir, `MQUtils.PublishAsync` ise dependency injection olmadan çalışır:

```csharp
// IMQProducer.PublishAsync: enjekte edilen producer, "orders" adlı kuyruk
await rabbit.PublishAsync("orders", note, ct);

// MQUtils.PublishAsync: statik yardımcı, "default" kuyruğu
await MQUtils.PublishAsync("default", note, ct);
```

Her kuyruğun `Services/OrderQueueConsumer.cs` içinde tipli bir consumer'ı vardır. Consumer `MQConsumerBase<DispatchNote>` sınıfından türer ve nesneye çevrilmiş mesajı `HandleAsync` içinde işler:

```csharp
public class OrderQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "IMQProducer.PublishAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}
```

`DefaultQueueConsumer` aynı yapıdadır ve `default` kuyruğunu dinler.

**Çalışırken görmek için.** Menü **6**'yı çalıştırın ve bir notu **IMQProducer.PublishAsync** (kuyruk `orders`) ya da **MQUtils.PublishAsync** (kuyruk `default`) ile gönderin. RabbitMQ sütunu `IMQProducer.PublishAsync → HandleAsync` ya da `MQUtils.PublishAsync → HandleAsync` etiketiyle dolar. RabbitMQ yönetim sayfasında (http://localhost:3345) `orders` ve `default` kuyrukları listelenir.

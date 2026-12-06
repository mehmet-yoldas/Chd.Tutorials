# MessageBrokers

Bu demo, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile takip işlerinin HTTP isteğinden çıkarılmasını gösterir. API notu Kafka topic'ine, adlandırılmış bir RabbitMQ kuyruğuna ya da varsayılan kuyruğa bırakır ve hemen cevap verir. Notu arka planda çalışan Kafka tüketicisi ve tipli RabbitMQ tüketicisi alır; her sütun, kendi tüketicisi notu aldığında dolar. Ekran giriş gerektirmez.

[English](README.md)

## Aç

Docker Desktop'ı başlatın, `Chd.Demo.Launcher`'ı çalıştırın ve **6**'yı seçin.

| Ne | Adres |
|---|---|
| MessageBrokers | http://localhost:3353 |
| API | http://localhost:3352 |
| Kafka | localhost:9094 |
| RabbitMQ | localhost:5673 |
| RabbitMQ yönetim | http://localhost:15673 |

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

# Oda

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) demosu. Bağlantı sayfa açık kaldığı sürece durur. Biri yazınca cümle o an bağlı olan herkese gider, yazanın ekranına da soketten geri döner. Fiyat ya da uyarı için tarayıcının tekrar sormasına gerek yoktur; API `BroadcastMessage` ile kendisi basar. Sayfa kapanınca o kişi sonraki cümleyi duymaz. Ekranda giriş yoktur.

Türkçe okuyanlar depo README'sinden buraya gelir. İngilizce sayfa [README.md](README.md).

## Aç

`Chd.Demo.Launcher`'ı çalıştırın ve **7**'yi seçin. Docker gerekmez.

| Ne | Adres |
|---|---|
| Oda | http://localhost:3355 |
| API | http://localhost:3354 |
| WebSocket | ws://localhost:6502/room |

`Program.cs` `AddWebSocketServices<RoomSocket>()` çağırır. Bu çağrı `WebSocketConfig` bölümünü okur ve soket sunucusunu başlatır.

## Ekranın anlattığı şey

HTTP bir kez sorar, cevap gelince biter. WebSocket açık kalır; iki taraf da sıradaki cümleyi söyleyebilir.

| Ne yaparsınız | Ne çalışır |
|---|---|
| Connect | Tarayıcı `ws://localhost:6502/room?token=ad` adresini açar. Sunucuda `OnOpen` çalışır |
| Send | Tarayıcı `{ ClientId, Data }` gönderir. `OnMessage` çalışır ve `Sessions.Broadcast` aynı metni gönderen dahil her açık sokete iletir |
| Announce from the API | `WebSocketClient.BroadcastMessage` bağlanır, gönderir ve kapanır. Açık olan her tarayıcı bunu alır |
| Close | `OnClose` çalışır ve o tarayıcı listeden düşer |

Üçüncü bir kişi için sayfayı ikinci bir pencerede açın. Her pencere ayrı bir açık sokettir.

## Kendiniz çalıştırın

```bash
cd Socket/Chd.Room.Api
dotnet run --urls http://localhost:3354
```

Başka bir terminalde:

```bash
npm run dev --prefix Socket/chd.room.web
```

`AddWebSocketServices`, `appsettings.json` dosyasını geçerli klasörden okur. API'yi `Socket/Chd.Room.Api` klasöründen çalıştırın. Visual Studio ve launcher bunu zaten yapar. `BaseUrl` `ws://localhost`, `Port` `6502`, `Endpoint` `room`.

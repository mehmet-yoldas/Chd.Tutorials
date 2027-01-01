# Oda

Bu demo, [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) ile bir API'ye tek kayıtla gerçek zamanlı kanal eklenmesini gösterir. İki istemci bağlı kalır, her mesaj ikisine birden yayınlanır; API de bir istek beklemeden `BroadcastMessage` ile duyuru gönderir. Ekran giriş gerektirmez.

[English](README.md)

## Aç

`Chd.Tutorials.Launcher`'ı çalıştırın ve **7**'yi seçin. Docker gerekmez.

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

## Bu demoda kullanılan kütüphaneler

API projesi tek bir Chd paketine başvurur: [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket).

### Bu demoda Chd.Web.Socket

**Nerede bağlanıyor?** `Program.cs`, bağlantıları yönetecek sınıfı belirterek soket sunucusunu tek kayıtla başlatır:

```csharp
builder.Services.AddWebSocketServices<RoomSocket>();
```

Adres, `appsettings.json` içindeki `WebSocketConfig` bölümünden gelir:

```json
"WebSocketConfig": { "BaseUrl": "ws://localhost", "Endpoint": "room", "Port": 6502 }
```

**Bu demoda ne yapıyor?** `Sockets/RoomSocket.cs` içindeki `RoomSocket`, `WebSocketConnectionManager`'dan türer ve üç kancayı ezer. Bu demoda her ezme yalnızca `base` çağırır; yani bağlantıların yönetimi ve açık her sokete yayın kütüphanenin kendi davranışıdır:

```csharp
public class RoomSocket : WebSocketConnectionManager
{
    protected override void OnOpen() { base.OnOpen(); }
    protected override void OnMessage(MessageEventArgs e) { base.OnMessage(e); }
    protected override void OnClose(CloseEventArgs e) { base.OnClose(e); }
}
```

API, duyuruyu kendiliğinden gönderebilir. `RoomController`, bağımlılık enjeksiyonundan `WebSocketClient` ve `WebSocketConfig` alır ve `BroadcastMessage` çağırır:

```csharp
[HttpPost("broadcast")]
public IActionResult Broadcast([FromBody] Announce request)
{
    _sockets.BroadcastMessage(new Message(request.Text.Trim(), "API"));
    return Ok(new { call = "WebSocketClient.BroadcastMessage" });
}
```

`GET /api/room`, `WebSocketConfig` içindeki soket adresini ve istemcinin bağlı olup olmadığını döndürür.

**Çalışırken görmek için.** Menü **7**'yi çalıştırın ve ekranı iki pencerede açın. Birinde mesaj gönderin: iki pencere de görür. Duyuru kutusuyla API'den gönderin: açık her pencere alır ve gönderen `API` olarak görünür.

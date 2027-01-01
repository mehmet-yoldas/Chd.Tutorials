# Room

This demo shows [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) adding a real-time channel to an API with a single registration. Two clients stay connected, every message is broadcast to both, and the API pushes announcements through `BroadcastMessage` without waiting for a request. The screen requires no login.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **7**. Docker is not required.

| What | Address |
|---|---|
| Room | http://localhost:3355 |
| API | http://localhost:3354 |
| WebSocket | ws://localhost:6502/room |

`Program.cs` calls `AddWebSocketServices<RoomSocket>()`. That reads the `WebSocketConfig` section and starts the socket server.

## What the screen shows

HTTP asks once and the answer ends. A WebSocket stays open, so either side can speak next.

| What you do | What runs |
|---|---|
| Connect | The browser opens `ws://localhost:6502/room?token=the name`. `OnOpen` runs on the server |
| Send | The browser sends `{ ClientId, Data }`. `OnMessage` runs and `Sessions.Broadcast` delivers that text to every open socket, including the sender |
| Announce from the API | `WebSocketClient.BroadcastMessage` connects, sends, and closes. Every open browser receives it |
| Close | `OnClose` runs and that browser drops off the list |

Open the page in a second window if you want a third person. Each window is another open socket.

## Run it yourself

```bash
cd Socket/Chd.Room.Api
dotnet run --urls http://localhost:3354
```

In another terminal:

```bash
npm run dev --prefix Socket/chd.room.web
```

`AddWebSocketServices` reads `appsettings.json` from the current directory, so run the API from `Socket/Chd.Room.Api`. Visual Studio and the launcher already do that. `BaseUrl` is `ws://localhost`, `Port` is `6502`, `Endpoint` is `room`.

## Libraries used in this demo

The API project references one Chd package, [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket).

### Chd.Web.Socket in this demo

**Where it is wired.** `Program.cs` starts the socket server with one registration, naming the class that handles the connections:

```csharp
builder.Services.AddWebSocketServices<RoomSocket>();
```

The address comes from the `WebSocketConfig` section of `appsettings.json`:

```json
"WebSocketConfig": { "BaseUrl": "ws://localhost", "Endpoint": "room", "Port": 6502 }
```

**What it does here.** `RoomSocket` in `Sockets/RoomSocket.cs` derives from `WebSocketConnectionManager` and overrides the three hooks. In this demo each override only calls `base`, so the connection handling and the broadcast to every open socket are the library's own behavior:

```csharp
public class RoomSocket : WebSocketConnectionManager
{
    protected override void OnOpen() { base.OnOpen(); }
    protected override void OnMessage(MessageEventArgs e) { base.OnMessage(e); }
    protected override void OnClose(CloseEventArgs e) { base.OnClose(e); }
}
```

The API pushes an announcement on its own. `RoomController` receives `WebSocketClient` and `WebSocketConfig` from dependency injection and calls `BroadcastMessage`:

```csharp
[HttpPost("broadcast")]
public IActionResult Broadcast([FromBody] Announce request)
{
    _sockets.BroadcastMessage(new Message(request.Text.Trim(), "API"));
    return Ok(new { call = "WebSocketClient.BroadcastMessage" });
}
```

`GET /api/room` returns the socket URL from `WebSocketConfig` and whether the client is connected.

**See it working.** Run menu **7** and open the screen in two windows. Send a message in one: both windows show it. Use the announce box to send from the API: every open window receives it, and the sender is shown as `API`.

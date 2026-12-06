# Room

A [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) demo. Two people stay connected, so one sentence reaches both without a refresh timer. The API can speak first: a price or a warning does not wait for the browser to ask. The screen has no login.

English readers of the repository README continue here. The Turkish page is [README.tr.md](README.tr.md).

## Open it

Run `Chd.Demo.Launcher` and choose **7**. Docker is not required.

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

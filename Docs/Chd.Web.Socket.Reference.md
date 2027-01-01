# Chd.Web.Socket Reference

Detailed reference for [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket/). The package README covers installation and the main usage.

## Contents

- [About](#about)
- [Installation](#installation)
- [Connection class](#connection-class)
- [Registration](#registration)
- [Configuration](#configuration)
- [Testing the connection](#testing-the-connection)
- [Broadcasting from a controller](#broadcasting-from-a-controller)
- [Tutorials](#tutorials)
- [API Reference](#api-reference)
- [Authors](#-authors)

## About

WebSocket is a protocol that provides full-duplex communication over a single TCP connection. WebSockets are often used in chat applications, online games and other applications that need real-time communication.

Chd.Web.Socket starts a WebSocket server on its own port inside an ASP.NET Core application. A message received from one client is forwarded to every connected client, and server code can broadcast a message to all clients. The package targets .NET 8 and .NET 10 and uses websocketsharp.core.

## Installation

Install the package with the .NET CLI:

```bash
dotnet add package Chd.Web.Socket --version 10.1.1
```

## Connection class

Create a connection class that inherits `WebSocketConnectionManager` and override `OnMessage`, `OnOpen` and `OnClose` when you need custom code. The class can take dependencies through its constructor only if it has a parameterless constructor as well, because the server creates it with `new()`.

```csharp
using Chd.Web.Socket.WebSocketSharp;
using WebSocketSharp;
using WebSocketSharp.Server;

public class SampleWebSocket : WebSocketConnectionManager
{
    protected override void OnMessage(MessageEventArgs e)
    {
        base.OnMessage(e);
    }

    protected override void OnOpen()
    {
        base.OnOpen();
    }

    protected override void OnClose(CloseEventArgs e)
    {
        base.OnClose(e);
    }
}
```

The base `OnMessage` parses the received text as a JSON `Message` with `Data` and `ClientId`, raises `OnMessageReceived`, and broadcasts the received text to all sessions. If the text is not valid JSON, the error is logged and nothing is broadcast.

```json
{ "Data": "Hello everyone", "ClientId": "user-1" }
```

When a client connects with a `token` query parameter, the base `OnOpen` stores the token for that session, and `OnClose` removes it. The token is not written to the console.

## Registration

Register the connection class with `AddWebSocketServices<T>()`. The call reads `WebSocketConfig` and starts the WebSocket server immediately.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWebSocketServices<SampleWebSocket>();
```

`AddWebSocketServices<T>()` registers `WebSocketConfig` and `WebSocketClient` as singletons. `ConfigureWebSocketServices()` on `IWebHostBuilder` registers the same two services but does not start a server.

## Configuration

Add a `WebSocketConfig` section to `appsettings.json`:

```json
"WebSocketConfig": {
  "BaseUrl": "ws://localhost",
  "Endpoint": "Chd",
  "Port": "6501"
}
```

| Key | Purpose |
|-----|---------|
| `BaseUrl` | Scheme and host of the server, for example `ws://localhost` |
| `Port` | Port of the WebSocket server |
| `Endpoint` | Path of the WebSocket service |

The server listens on `BaseUrl:Port`, and clients connect to `BaseUrl:Port/Endpoint`.

## Testing the connection

Run the application and connect a WebSocket client to `ws://localhost:6501/Chd`. The [Simple Web Socket Client](https://chromewebstore.google.com/detail/simple-websocket-client/gobngblklhkgmjhbpbdlkglbhhlafjnh) browser extension can be used for this; search for "simplewebsocket" in the Chrome Web Store. Send a JSON message and the other connected clients receive it.

## Broadcasting from a controller

`WebSocketClient.BroadcastMessage()` sends a `Message` to all connected clients. The message is serialized to JSON before it is sent.

```csharp
using Chd.Web.Socket.WebSocketSharp;
using Microsoft.AspNetCore.Mvc;
using Services.WebSockets;

[Route("[controller]")]
[ApiController]
public class WebSocketController : ControllerBase
{
    private readonly WebSocketClient _webSocketClient;

    public WebSocketController(WebSocketClient webSocketConnectionManager)
    {
        _webSocketClient = webSocketConnectionManager;
    }

    [Route("BroadcastMessage")]
    [HttpGet]
    public string? BroadcastMessage(string message, string clientId)
    {
        _webSocketClient.BroadcastMessage(new Message(message, clientId));
        return "Ok";
    }
}
```

## Tutorials

The Room API in Chd.Tutorials starts a server with `AddWebSocketServices<RoomSocket>()` and broadcasts from a controller.

- [Chd.Room.Api](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Socket/Chd.Room.Api)
- [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials)

## API Reference

| Member | Description |
|--------|-------------|
| `AddWebSocketServices<T>()` | Registers the configuration and `WebSocketClient`, and starts the server with `T` as the connection class. |
| `ConfigureWebSocketServices()` | Registers the configuration and `WebSocketClient` on an `IWebHostBuilder` without starting a server. |
| `WebSocketConnectionManager` | Base connection class. Forwards received messages to all sessions. |
| `WebSocketConnectionManager.OnMessageReceived` | Event raised for each received message that parses as a `Message`. |
| `WebSocketClient.BroadcastMessage(Message)` | Sends a message to all connected clients. |
| `WebSocketClient.Connected` | `true` when the server started. |
| `WebSocketClient.Dispose()` | Stops the server. |
| `Message(data, clientId)` | Message with `Data` and `ClientId`. |
| `WebSocketConfig` | `BaseUrl`, `Port`, `Endpoint`, and the computed `WebSocketServerUrl` and `WebSocketEndpointUrl`. |
| `Chat`, `Echo` | Sample websocketsharp behaviors. They are not registered by `AddWebSocketServices<T>()`. |

## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

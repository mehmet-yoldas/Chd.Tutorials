using Chd.Web.Socket.WebSocketSharp;
using Microsoft.AspNetCore.Mvc;
using Services.WebSockets;

namespace Chd.Room.Api.Controllers;

[ApiController]
[Route("api/room")]
public class RoomController : ControllerBase
{
    private readonly WebSocketClient _sockets;
    private readonly WebSocketConfig _config;

    public RoomController(WebSocketClient sockets, WebSocketConfig config)
    {
        _sockets = sockets;
        _config = config;
    }

    [HttpGet]
    public IActionResult Info()
    {
        return Ok(new
        {
            url = _config.WebSocketEndpointUrl,
            connected = _sockets.Connected,
            call = "AddWebSocketServices<RoomSocket>"
        });
    }

    [HttpPost("broadcast")]
    public IActionResult Broadcast([FromBody] Announce request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return BadRequest("Text is required.");

        _sockets.BroadcastMessage(new Message(request.Text.Trim(), "API"));
        return Ok(new { call = "WebSocketClient.BroadcastMessage" });
    }
}

public class Announce
{
    public string? Text { get; set; }
}

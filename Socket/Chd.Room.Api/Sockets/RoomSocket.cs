using Chd.Web.Socket.WebSocketSharp;
using WebSocketSharp;

namespace Chd.Room.Api.Sockets;

public class RoomSocket : WebSocketConnectionManager
{
    protected override void OnOpen()
    {
        base.OnOpen();
    }

    protected override void OnMessage(MessageEventArgs e)
    {
        base.OnMessage(e);
    }

    protected override void OnClose(CloseEventArgs e)
    {
        base.OnClose(e);
    }
}

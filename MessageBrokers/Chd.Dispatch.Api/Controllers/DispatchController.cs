using Chd.Dispatch.Api.Models;
using Chd.Kafka;
using Chd.MQ;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Dispatch.Api.Controllers;

[ApiController]
[Route("api/dispatch")]
public class DispatchController : ControllerBase
{
    private readonly MessageProducer _kafka;
    private readonly Producer<DispatchNote> _rabbit;

    public DispatchController(MessageProducer kafka, Producer<DispatchNote> rabbit)
    {
        _kafka = kafka;
        _rabbit = rabbit;
    }

    [HttpGet]
    public IActionResult List()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(Chd.Dispatch.Api.Services.DispatchInbox.All());
    }

    [HttpPost]
    public IActionResult Send([FromBody] DispatchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return BadRequest("Text is required.");

        var note = new DispatchNote { Text = request.Text.Trim() };
        switch (request.Call)
        {
            case "rabbit":
                note.Bus = "orders";
                if (!_rabbit.SendMessage(note, false, "orders"))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, "Producer.SendMessage returned false.");
                return Ok(new { call = "Producer<DispatchNote>.SendMessage" });
            case "mqutils":
                note.Bus = "default";
                var result = MQUtils.Send(note);
                if (!result.Succeded)
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, "MQUtils.Send returned Succeded false.");
                return Ok(new { call = "MQUtils.Send" });
            default:
                note.Bus = "orders";
                _kafka.Produce("orders", note);
                return Ok(new { call = "MessageProducer.Produce" });
        }
    }
}

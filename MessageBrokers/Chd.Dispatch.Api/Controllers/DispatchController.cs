using Chd.Dispatch.Api.Models;
using Chd.Kafka;
using Chd.MQ;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Dispatch.Api.Controllers;

[ApiController]
[Route("api/dispatch")]
public class DispatchController(IKafkaProducer kafka, IMQProducer rabbit) : ControllerBase
{
    [HttpGet]
    public IActionResult List()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(Chd.Dispatch.Api.Services.DispatchInbox.All());
    }

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] DispatchRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return BadRequest("Text is required.");

        var note = new DispatchNote { Text = request.Text.Trim() };
        switch (request.Call)
        {
            case "rabbit":
                note.Bus = "orders";
                await rabbit.SendAsync("orders", note, ct);
                return Ok(new { call = "IMQProducer.SendAsync" });
            case "mqutils":
                note.Bus = "default";
                await MQUtils.SendAsync("default", note, ct);
                return Ok(new { call = "MQUtils.SendAsync" });
            default:
                note.Bus = "orders";
                await kafka.ProduceAsync("orders", note, ct);
                return Ok(new { call = "IKafkaProducer.ProduceAsync" });
        }
    }
}

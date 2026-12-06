using Chd.Climate.Api.Models;
using Chd.Climate.Api.Services;
using Chd.MQTT.Config;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Chd.Climate.Api.Controllers;

[ApiController]
[Route("api/climate")]
public class ClimateController(ClimateBoard board, IOptions<MQTTConfig> mqtt) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(board.View($"{mqtt.Value.Host}:{mqtt.Value.Port}"));
    }

    [HttpPut("interval")]
    public IActionResult Interval(IntervalRequest request)
    {
        if (request.Seconds is < 1 or > 60)
            return BadRequest("Choose a whole number of seconds from 1 to 60.");

        board.SetInterval(request.Seconds);
        return Ok(board.View($"{mqtt.Value.Host}:{mqtt.Value.Port}"));
    }
}

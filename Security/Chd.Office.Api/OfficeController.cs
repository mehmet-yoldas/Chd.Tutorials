using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api")]
public class OfficeController : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("session")]
    public async Task<IActionResult> OpenSession([FromBody] LoginRequest request)
    {
        var application = string.IsNullOrWhiteSpace(request.ApplicationName) ? "KUSYS" : request.ApplicationName.Trim();
        using var client = new HttpClient();
        using var response = await client.PostAsJsonAsync("http://localhost:3364/TokenBuilder/login", new
        {
            userName = request.UserName,
            password = request.Password,
            applicationName = application,
        });
        var token = (await response.Content.ReadAsStringAsync()).Trim().Trim('"');
        if (!response.IsSuccessStatusCode || token is "" or "Error")
            return Unauthorized();
        return Ok(new { token });
    }

    [Authorize]
    [HttpGet("session")]
    public IActionResult CurrentSession()
    {
        return Ok(new
        {
            userName = User.Identity?.Name,
            roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray(),
        });
    }
}

public record LoginRequest(string? UserName, string? Password, string? ApplicationName);

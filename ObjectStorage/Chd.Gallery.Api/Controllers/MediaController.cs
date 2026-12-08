using Chd.Gallery.Api.Models;
using Chd.Gallery.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Gallery.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private readonly MediaStore _store;

    public MediaController(IWebHostEnvironment environment)
    {
        _store = MediaStore.Open(environment);
    }

    [HttpGet]
    public async Task<GalleryView> List()
    {
        Response.Headers.CacheControl = "no-store";
        return await _store.ViewAsync();
    }

    [HttpGet("{*name}")]
    public async Task<IActionResult> Get(
        string name, uint? width, uint? height, int? percentage, string? aspect, bool? ignoreAspect)
    {
        var file = await _store.ReadAsync(name, width, height, percentage, aspect, ignoreAspect);
        if (file == null)
            return NotFound();
        return File(file.Value.Bytes, file.Value.ContentType);
    }

    [HttpPost]
    public async Task<ActionResult<UploadOutcome>> Upload([FromForm] UploadRequest request)
    {
        var outcome = await _store.SaveAsync(request);
        if (outcome.Items.Count == 0)
            return BadRequest(string.Join(" ", outcome.Errors));
        return Ok(outcome);
    }

    [HttpPut("{*name}")]
    public async Task<IActionResult> Replace(string name, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Choose a file.");
        var error = await _store.ReplaceAsync(name, file);
        return error == null ? NoContent() : BadRequest(error);
    }

    [HttpDelete("{*name}")]
    public async Task<IActionResult> Delete(string name, bool permanent = false)
    {
        var error = await _store.RemoveAsync(name, permanent);
        return error == null ? NoContent() : BadRequest(error);
    }
}

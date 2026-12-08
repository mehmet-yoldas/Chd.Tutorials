using Chd.Gallery.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Gallery.Api.Controllers;

[ApiController]
[Route("api/disk")]
public class DiskController : ControllerBase
{
    private readonly MediaStore _store;

    public DiskController(IWebHostEnvironment environment)
    {
        _store = MediaStore.Open(environment);
    }

    [HttpGet("{name}")]
    public IActionResult Get(string name)
    {
        var file = _store.ReadDisk(name);
        if (file == null)
            return NotFound();
        return File(file.Value.Bytes, file.Value.ContentType);
    }

    [HttpDelete("{name}")]
    public IActionResult Delete(string name) =>
        _store.RemoveDisk(name) ? NoContent() : NotFound();
}

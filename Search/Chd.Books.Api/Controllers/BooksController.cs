using Chd.Books.Api.Services;
using Chd.Common.Searching;
using Lucene.Net.QueryParsers.Classic;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Books.Api.Controllers;

[ApiController]
[Route("api")]
public class BooksController(BookLibrary library) : ControllerBase
{
    [HttpGet("books")]
    public IActionResult List()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(library.List());
    }

    [HttpPost("books/{id}/index")]
    public IActionResult Index(string id)
    {
        if (!library.Exists(id))
            return NotFound();
        if (!library.StartIndexing(id))
            return Conflict("This book is already being downloaded or indexed.");
        return Accepted();
    }

    [HttpGet("books/{id}/pages/{number:int}")]
    public IActionResult Page(string id, int number)
    {
        var page = library.GetPage(id, number);
        return page == null ? NotFound() : Ok(page);
    }

    [HttpGet("search")]
    public IActionResult Search([FromQuery] string? q, [FromQuery] SearchLanguage language = SearchLanguage.English)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Type a word to search.");
        if (!BookLibrary.Languages.Contains(language))
            return BadRequest("Choose Turkish or English.");

        try
        {
            return Ok(library.Search(q.Trim(), language));
        }
        catch (ParseException)
        {
            return BadRequest("The search text could not be read. Try plain words.");
        }
    }
}

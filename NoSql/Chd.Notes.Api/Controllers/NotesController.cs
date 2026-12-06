using Chd.Mongo.Client;
using Chd.Notes.Api.Models;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace Chd.Notes.Api.Controllers;

[ApiController]
[Route("api/notes")]
public class NotesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        try
        {
            var fromClass = await ConnectionManager.GetTable<Note>().Find(FilterDefinition<Note>.Empty).ToListAsync();
            var fromNamed = await ConnectionManager.GetTable<Note>("notes").Find(FilterDefinition<Note>.Empty).ToListAsync();
            Response.Headers.CacheControl = "no-store";
            return Ok(fromClass.Concat(fromNamed));
        }
        catch (MongoException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] NoteInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            return BadRequest("Title is required.");

        var note = new Note
        {
            Title = input.Title.Trim(),
            Body = input.Body?.Trim() ?? "",
            Via = ViaName(input.Via)
        };

        try
        {
            await Table(input.Via).InsertOneAsync(note);
            return Ok(note);
        }
        catch (MongoException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Replace(string id, [FromBody] NoteInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            return BadRequest("Title is required.");

        var note = new Note
        {
            Id = id,
            Title = input.Title.Trim(),
            Body = input.Body?.Trim() ?? "",
            Via = ViaName(input.Via)
        };

        try
        {
            var result = await Table(input.Via).ReplaceOneAsync(item => item.Id == id, note);
            if (result.MatchedCount == 0)
                return NotFound();
            return Ok(note);
        }
        catch (MongoException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, [FromQuery] string? via)
    {
        try
        {
            var result = await Table(via).DeleteOneAsync(item => item.Id == id);
            if (result.DeletedCount == 0)
                return NotFound();
            return NoContent();
        }
        catch (MongoException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }

    private static IMongoCollection<Note> Table(string? via) =>
        string.Equals(via, "named", StringComparison.OrdinalIgnoreCase)
            ? ConnectionManager.GetTable<Note>("notes")
            : ConnectionManager.GetTable<Note>();

    private static string ViaName(string? via) =>
        string.Equals(via, "named", StringComparison.OrdinalIgnoreCase)
            ? "GetTable<Note>(\"notes\")"
            : "GetTable<Note>()";
}

using Chd.Notes.Api.Models;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace Chd.Notes.Api.Controllers;

[ApiController]
[Route("api/notes")]
public class NotesController : ControllerBase
{
    private readonly IMongoCollection<Note> _notes;

    public NotesController(IMongoDatabase database)
    {
        _notes = database.GetCollection<Note>(nameof(Note));
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        try
        {
            var notes = await _notes.Find(FilterDefinition<Note>.Empty).ToListAsync();
            Response.Headers.CacheControl = "no-store";
            return Ok(notes);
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
            Body = input.Body?.Trim() ?? ""
        };

        try
        {
            await _notes.InsertOneAsync(note);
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
            Body = input.Body?.Trim() ?? ""
        };

        try
        {
            var result = await _notes.ReplaceOneAsync(item => item.Id == id, note);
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
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            var result = await _notes.DeleteOneAsync(item => item.Id == id);
            if (result.DeletedCount == 0)
                return NotFound();
            return NoContent();
        }
        catch (MongoException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, exception.Message);
        }
    }
}

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Chd.Notes.Api.Models;

[BsonIgnoreExtraElements]
public class Note
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";
}

public class NoteInput
{
    public string? Title { get; set; }

    public string? Body { get; set; }
}

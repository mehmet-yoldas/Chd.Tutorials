# Notes

This demo shows [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) connecting an API to MongoDB with a single registration. `AddMongoDB()` reads the `MongoDB` section and registers one shared client and `IMongoDatabase` in the container. The controller simply asks for `IMongoDatabase` in its constructor and works with the full driver API. New fields require no migration. The screen requires no login.

[Türkçe](README.tr.md)

## Open it

Start Docker Desktop, run `Chd.Tutorials.Launcher`, and choose **5**.

| What | Address |
|---|---|
| Notes | http://localhost:3351 |
| API | http://localhost:3350 |
| MongoDB | localhost:3342 |

User `mongoadmin`, password `mongoadmin`, database `notes`, collection `Note`.

`Program.cs` calls `builder.Services.AddMongoDB()`. That reads the `MongoDB` section in `appsettings.json` from the API project directory.

## What the screen runs

`AddMongoDB` builds the connection string and registers `MongoClient` and `IMongoDatabase` as singletons. `NotesController` receives `IMongoDatabase` through constructor injection and opens the `Note` collection once:

```csharp
public NotesController(IMongoDatabase database)
{
    _notes = database.GetCollection<Note>(nameof(Note));
}
```

| Button | Driver call |
|---|---|
| InsertOne | `_notes.InsertOneAsync(note)` |
| ReplaceOne | `_notes.ReplaceOneAsync(item => item.Id == id, note)` |
| DeleteOne | `_notes.DeleteOneAsync(item => item.Id == id)` |

The list calls `_notes.Find(FilterDefinition<Note>.Empty)`.

## Run it yourself

```bash
docker compose -f NoSql/Chd.Notes.Api/docker-compose.yml up -d
cd NoSql/Chd.Notes.Api
dotnet run --urls http://localhost:3350
```

In another terminal:

```bash
npm run dev --prefix NoSql/chd.notes.web
```

`AddMongoDB` reads `appsettings.json` from the current directory, so run the API from `NoSql/Chd.Notes.Api`. Visual Studio and the launcher already do that. `Host` is `localhost`, `Port` is `3342`, `UserName` and `Password` are `mongoadmin`, `Database` is `notes`.

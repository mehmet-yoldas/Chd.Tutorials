# Notes

A [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) demo. A note can gain a field without a migration, and this API does not rebuild the Mongo client to do it. `AddMongoDB` opens the database from the `MongoDB` section. Save, replace, and delete go through `GetTable<Note>()` or `GetTable<Note>("notes")`. The screen has no login.

English readers of the repository README continue here. The Turkish page is [README.tr.md](README.tr.md).

## Open it

Start Docker Desktop, run `Chd.Demo.Launcher`, and choose **5**.

| What | Address |
|---|---|
| Notes | http://localhost:3351 |
| API | http://localhost:3350 |
| MongoDB | localhost:27018 |

User `mongoadmin`, password `mongoadmin`, database `notes`, collection `Note`.

`Program.cs` calls `builder.Services.AddMongoDB()`. That reads the `MongoDB` section in `appsettings.json` from the API project directory.

## What the screen runs

The **Call** list is the library method. `AddMongoDB` already called `ConnectionStringHelper.BuildMongoDBConnectionString` and `ConnectionManager.RegisterMongoServer`.

| Call | What runs |
|---|---|
| GetTable&lt;Note&gt;().InsertOne | `ConnectionManager.GetTable<Note>()`. The collection name is the class name, `Note` |
| GetTable&lt;Note&gt;("notes").InsertOne | `ConnectionManager.GetTable<Note>("notes")` |

**ReplaceOne** and **DeleteOne** use the same `GetTable` overload that saved the note. The list calls `Find` on both collections.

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

`AddMongoDB` reads `appsettings.json` from the current directory, so run the API from `NoSql/Chd.Notes.Api`. Visual Studio and the launcher already do that. `Host` is `localhost`, `Port` is `27018`, `UserName` and `Password` are `mongoadmin`, `Database` is `notes`.

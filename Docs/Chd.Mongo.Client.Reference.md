# Chd.Mongo.Client Reference

Detailed reference for [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client/). The package README covers installation and the main usage.

## Contents

- [About](#about)
- [Installation](#installation)
- [Configuration](#configuration)
- [Dependency Injection](#dependency-injection)
- [ConnectionManager](#connectionmanager)
- [Tutorials](#tutorials)
- [API Reference](#api-reference)
- [Authors](#-authors)

## About

MongoDB is a document database that stores documents with nested sub-documents, which makes the data model flexible while still supporting queries and indexes.

Chd.Mongo.Client builds the MongoDB connection string from configuration and registers `MongoClient` and `IMongoDatabase` in dependency injection. It also offers `ConnectionManager` for code that is not resolved from DI. The package targets .NET 8 and .NET 10 and uses MongoDB.Driver 2.20.0.

## Installation

Install the package with the .NET CLI:

```bash
dotnet add package Chd.Mongo.Client --version 10.1.1
```

NuGet Package Manager:

```powershell
Install-Package Chd.Mongo.Client -Version 10.1.1
```

Package reference (.csproj):

```xml
<PackageReference Include="Chd.Mongo.Client" Version="10.1.1" />
```

## Configuration

`AddMongoDB()` reads the `MongoDB` section from `appsettings.json` and `appsettings.{ASPNETCORE_ENVIRONMENT}.json` in the current working directory, and from environment variables.

```json
"MongoDB": {
  "Host": "192.168.1.5",
  "UserName": "mongoadmin",
  "Password": "adminxxxx",
  "Port": "6005",
  "Database": "TestDatabase"
}
```

| Key | Required | Purpose |
|-----|----------|---------|
| `Host` | yes | MongoDB server host |
| `Port` | yes | MongoDB server port |
| `Database` | yes | Database name |
| `UserName` | no | User name, empty when missing |
| `Password` | no | Password, empty when missing |

If `Host`, `Database` or a numeric `Port` is missing, `AddMongoDB()` throws an `InvalidOperationException`. The connection string is built as `mongodb://UserName:Password@Host:Port`.

## Dependency Injection

There are two ways to use the library: ASP.NET Core dependency injection, or the static `ConnectionManager`.

### Registering the database

Call `AddMongoDB()` in `Program.cs`. It registers `MongoClient` and `IMongoDatabase` as singletons, so controllers and services can take `IMongoDatabase` in their constructor.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMongoDB();
```

`AddMongoDB(databaseName, connectionString)` overrides the database name, the connection string, or both. The `MongoDB` section is still read and must contain `Host`, `Port` and `Database`. Only the first call registers the server; later calls are ignored.

```csharp
builder.Services.AddMongoDB(databaseName: "Reports");

builder.Services.AddMongoDB(connectionString: "mongodb://mongoadmin:secret@192.168.1.5:6005");
```

### Using IMongoDatabase

The controller below inserts a document into `testCollection`. The same code works in a service class.

```csharp
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

public class MongoDBTestController : Controller
{
    public IMongoDatabase Database { get; }

    public MongoDBTestController(IMongoDatabase database)
    {
        Database = database;
    }

    [Route("InsertDataToMongoDB")]
    [HttpGet]
    public string? InsertDataToMongoDB()
    {
        Database.GetCollection<DataContainer>("testCollection").InsertOne(new DataContainer { Id = 3, Name = "Mehmet" });
        return "Ok";
    }
}

public class DataContainer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
```

Run the application and call `InsertDataToMongoDB` from Swagger. The inserted document can be viewed in MongoDB Compass.

## ConnectionManager

`ConnectionManager` exposes the registered server through static members, so it can be used outside injectable classes. It uses the connection that `AddMongoDB()` registered. `RegisterMongoServer(connectionString)` sets the connection string directly, but the database name still comes from the `MongoDB` section that `AddMongoDB()` reads, so call `AddMongoDB()` at startup as well.

```csharp
using Chd.Mongo.Client;
using Chd.Mongo.Client.Helpers;

var mongoConnectionString = ConnectionStringHelper.BuildMongoDBConnectionString("mongoadmin", "chd_library_admin", "192.168.1.5", 6005);
ConnectionManager.RegisterMongoServer(mongoConnectionString);
```

After registration, `GetTable<T>()` returns a collection. Without a name, the collection is named after the type `T`.

```csharp
using Chd.Mongo.Client;

public static void InsertDataToMongoDB()
{
    ConnectionManager.GetTable<DataContainer>().InsertOne(new DataContainer { Id = 3, Name = "Mehmet" });
}
```

`ConnectionManager.Database` returns the `IMongoDatabase`, and `ConnectionManager.MongoConnection` returns the `MongoClient`. Accessing them before the server is registered throws an exception.

## Tutorials

The Notes API in Chd.Tutorials registers MongoDB with `AddMongoDB()` and uses `IMongoDatabase` in its controller.

- [Chd.Notes.Api](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/NoSql/Chd.Notes.Api)
- [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials)

## API Reference

| Member | Description |
|--------|-------------|
| `AddMongoDB(databaseName = null, connectionString = null)` | Reads the `MongoDB` section and registers `MongoClient` and `IMongoDatabase`. Declared in the global namespace. |
| `ConnectionManager.RegisterMongoServer(string server)` | Sets the connection string used by `ConnectionManager`. |
| `ConnectionManager.MongoConnection` | The `MongoClient`. |
| `ConnectionManager.Database` | The `IMongoDatabase` named by `MongoDB:Database`. |
| `ConnectionManager.GetTable<T>()` | Collection named after `T`. |
| `ConnectionManager.GetTable<T>(string table)` | Collection with the given name. |
| `ConnectionStringHelper.BuildMongoDBConnectionString(username, password, host, port)` | Returns `mongodb://username:password@host:port`. |

## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

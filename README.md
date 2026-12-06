# CHD Tutorials

[Read this page in Turkish](README.tr.md)

## What does this repository demonstrate?

| Business need | CHD solution | Working example |
|---|---|---|
| Prevent conflicting operations across multiple instances | Redis-based distributed lock, idempotency, and saga coordination | Stock, payment, and order scenarios |
| Remove repetitive DTO/entity conversion code | Compile-time generated, strongly typed C# mappings | POS models and mapping benchmark |
| Apply logging and caching consistently | Attribute-based cross-cutting concerns | Product API operations |
| Version database structure and seed data | C# migrations with explicit `Up` and `Down` methods | POS PostgreSQL schema and sample data |
| Change approval processes without redeploying code | Stored workflow definitions with guards and actions | Purchase approval demo |
| Produce consistent CRUD screens quickly | C# metadata consumed by an API and React UI | POS administration panel |
| Store files and deliver images at the right size and weight | S3-compatible storage with stream-based image processing on upload and on read | Media gallery |
| Keep evolving data without migrations | A shared MongoDB connection and convention-based typed collections | NoSQL notes |
| Respond quickly while follow-up work runs elsewhere | Kafka publishing with hosted consumers, and typed RabbitMQ queues | MessageBrokers |
| Show changes on every screen the moment they happen | A configured WebSocket server with broadcast and server push | WebSocket room |

## Contents

- [Start with a working demo](#start-with-a-working-demo)
- [Recommended learning path](#recommended-learning-path)
- [Run the projects](#run-the-projects)
- [Libraries and use cases](#libraries-and-use-cases)
- [Chd.Coordination](#chdcoordination)
- [Chd.Mapping.Roslyn](#chdmappingroslyn)
- [Chd.Logging](#chdlogging)
- [Chd.Caching](#chdcaching)
- [Chd.Migrations](#chdmigrations)
- [Chd.Workflow](#chdworkflow)
- [Chd.AutoUI](#chdautoui)
- [Chd.Min.IO](#chdminio)
- [Chd.Mongo.Client](#chdmongoclient)
- [Chd.Kafka](#chdkafka)
- [Chd.MQ](#chdmq)
- [Chd.Web.Socket](#chdwebsocket)
- [License](#license)

## Start with a working demo

The easiest way to understand this repository is to run `Chd.Demo.Launcher`:

1. Start Docker Desktop for **Workflow After**, **Chd Auto UI**, **Media gallery**, **NoSQL notes**, and **MessageBrokers**. **Workflow Before** uses SQLite and does not require Docker. **WebSocket room** does not require Docker.
2. In Visual Studio, set `Chd.Demo.Launcher` as the startup project.
3. Press F5 and choose a demo from the menu.
4. Try the user-facing flow first, then inspect the API and source code behind the decision.

For the purchase-approval comparison, open the two menu options:

- **Workflow Before:** the next approval step is decided by `Route` conditions in the API source code. The UI is at `http://localhost:3337/` and the API is at `http://localhost:3336/`.
- **Workflow After:** the next approval step comes from an editable workflow definition in the database. The UI is at `http://localhost:3339/` and the API is at `http://localhost:3338/`.

The difference is not just visual: in Before, the approval route is maintained in code; in After, an authorized user can change the route in Designer. Routing-rule changes do not require a code update or new application release.

The launcher menu includes **Chd Auto UI**, a working POS demo.

**Media gallery** (menu 4, [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO)) stores files on S3-compatible MinIO and processes images on the upload stream: format, size limit, dimensions, and resizing on read. Screen http://localhost:3349/, API http://localhost:3348/, MinIO console http://localhost:9011/ (`minioadmin` / `minioadmin`, bucket `gallery`). [Gallery walkthrough](Gallery/Chd.Gallery.Api/README.md).

**NoSQL notes** (menu 5, [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client)) opens MongoDB from configuration and works with typed collections through the full driver API. Screen http://localhost:3351/, API http://localhost:3350/, MongoDB on port 27018 (`mongoadmin` / `mongoadmin`, database `notes`). [Notes walkthrough](NoSql/Chd.Notes.Api/README.md).

**MessageBrokers** (menu 6, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ)) hands work to Kafka and RabbitMQ and shows each note when that broker's consumer receives it. Screen http://localhost:3353/, API http://localhost:3352/, Kafka on port 9094, RabbitMQ on port 5673 (`rabbitadmin` / `rabbitadmin`, management http://localhost:15673/). [MessageBrokers walkthrough](MessageBrokers/Chd.Dispatch.Api/README.md).

**WebSocket room** (menu 7, [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket)) keeps two clients connected, broadcasts every message to both, and lets the API push on its own. Screen http://localhost:3355/, API http://localhost:3354/, socket `ws://localhost:6502/room`. Docker is not required. [Room walkthrough](Socket/Chd.Room.Api/README.md).

**Working examples for reducing infrastructure code and shipping safer, faster .NET business applications with CHD libraries.**

This repository is more than a collection of copyable API calls. It connects distributed locking to stock scenarios, source-generated mapping to a POS interface, approval decisions to mutable workflow definitions, and CRUD screens to C# metadata in complete applications.

## Recommended learning path

1. Run **Coordination** and observe the practical difference between a distributed lock and idempotency.
2. Run option **6** in `Chd.LoadTests` to compare 1,000-item mapping batches; then inspect the generated conversion code instead of manually copying properties.
3. Explore the **POS demo** to see caching, logging, migrations, and AutoUI working together.
4. Compare **Purchasing Before/After** to understand the maintenance cost of changing a workflow.

## Run the projects

Set either project as the startup project in Visual Studio, right-click it, choose **Set as Startup Project**, and press F5.

| Startup project | Purpose |
|---|---|
| `Chd.Demo.Launcher` | Starts one of the integrated API and web demos and opens it in the browser. |
| `Chd.LoadTests` | Runs load-test scenarios and exposes their metrics in Grafana. |

### Demo launcher choices

| Menu choice | Browser | API and data |
|---|---|---|
| **Chd Auto UI** | http://localhost:4000 | API at http://localhost:5218; data in `chd_pos` |
| **Workflow Before** | http://localhost:3337 | API at http://localhost:3336; standalone SQLite database |
| **Workflow After** | http://localhost:3339 | API at http://localhost:3338; workflow data in `chd_purchasing_workflow` |
| **Media gallery** | http://localhost:3349 | [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO). API at http://localhost:3348; pictures and videos in MinIO on port 9010. [Walkthrough](Gallery/Chd.Gallery.Api/README.md) |
| **NoSQL notes** | http://localhost:3351 | [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client). API at http://localhost:3350; documents in MongoDB on port 27018. [Walkthrough](NoSql/Chd.Notes.Api/README.md) |
| **MessageBrokers** | http://localhost:3353 | [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). API at http://localhost:3352; Kafka on port 9094 and RabbitMQ on port 5673. [Walkthrough](MessageBrokers/Chd.Dispatch.Api/README.md) |
| **WebSocket room** | http://localhost:3355 | [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket). API at http://localhost:3354; socket at ws://localhost:6502/room. [Walkthrough](Socket/Chd.Room.Api/README.md) |

Docker Desktop must be running for the PostgreSQL-based demos. The launcher creates PostgreSQL on port 3333 and creates missing databases during startup. The POS demo also starts Redis on port 3334 and sends Graylog events to port 3335.

Redis is also required by Coordination and the load-test project:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

## Libraries and use cases

| Library | Primary benefit | Working scenario |
|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Prevent duplicate or concurrent work in distributed systems | Orders, stock, and payments |
| [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) | Generate DTO/entity assignments at compile time; no IMapper/profile setup for the generated conversion | POS API and mapping load test |
| [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) | Record method inputs, results, and duration with one attribute | POS product operations |
| [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) | Cache method results in Redis and invalidate them through named keys | Product lists |
| [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) | Version database schemas and seed data in C# | POS PostgreSQL setup |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Replace hard-coded approval branches with a stored, editable definition | Leave, support, and purchase processes |
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | Generate consistent forms and grids from one metadata model | POS and CRUD administration screens |
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | S3-compatible storage with built-in image processing on the upload stream; one-line setup, no extra packages | [Media gallery](Gallery/Chd.Gallery.Api/README.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | A shared, correctly scoped MongoDB connection and typed collections from configuration | [NoSQL notes](NoSql/Chd.Notes.Api/README.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | JSON publishing in one call and consumers that run as hosted services | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | Typed RabbitMQ producers and consumers with acknowledgement and requeue on failure | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | A WebSocket server from configuration, with lifecycle hooks, broadcast, and server push | [WebSocket room](Socket/Chd.Room.Api/README.md) |

## Chd.Coordination

Add the package, then register it once. After that, inject `ICoordinator`.

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});
```

**Lock.** One key has one holder. A second caller with that key waits until the first call finishes or the TTL ends. Different keys do not wait for each other.

```csharp
await coordinator.Lock.RunAsync(
    key: "inventory:product-123",
    ttl: TimeSpan.FromSeconds(10),
    async ct => await UpdateStock(ct));
```

**Idempotency.** The same key runs the body once. A retry inside the TTL returns without running the body again.

```csharp
await coordinator.Idempotency.RunAsync(
    key: "payment:456",
    ttl: TimeSpan.FromMinutes(10),
    async () => await ProcessPayment());
```

**Saga.** A long job is a list of named steps. The names are what you read back when the job stops halfway.

```csharp
await coordinator.Saga.RunAsync("order:789", async saga =>
{
    await saga.Step("reserve", async () => await Reserve());
    await saga.Step("charge", async () => await Charge());
    await saga.Step("ship", async () => await Ship());
});
```

Open the console and pick a lesson from the menu. The choices are lock, idempotency, saga, and one scenario that uses all three.

```bash
cd Coordination/Chd.Coordination.Examples
dotnet run
```

The same calls are covered by `dotnet test` in `Chd.UnitTest`. Run the [English coordination examples](./Coordination/Chd.Coordination.Examples/README.md) to try the library.

## Chd.Mapping.Roslyn

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) maps two objects. Mark the DTO with `[MapTo]` and declare that DTO as `partial`; the target entity does not have to be `partial`. The build generates an implicit conversion in each direction, so you can assign one object to the other.

```bash
dotnet add package Chd.Mapping.Roslyn
```

The copy used to be a list of properties.

```csharp
var product = new Product
{
    Name = dto.Name,
    Price = dto.Price,
    Barcode = dto.Barcode
};

var back = new ProductDto
{
    Name = product.Name,
    Price = product.Price,
    Barcode = product.Barcode
};
```

The generated assignment copies same-named properties. If a `[MapProperty]` expression refers to a source member that does not exist, the generator reports the error during the build.

```csharp
using Chd.Mapping.Abstractions;

[MapTo(typeof(Product))]
public partial class ProductDto
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string? Barcode { get; set; }
}

public partial class Product
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string? Barcode { get; set; }
}

Product product = dto;
ProductDto back = product;
```

The POS sample does this in `Chd.Pos.Api`. `Product product = dto` creates the row. `ProductDto dto = product` fills the screen. A field that exists only on the DTO, such as `CategoryName`, is set on the next line.

The build generates these operators as ordinary C#; the application calls them directly. You maintain neither a second set of property assignments nor a runtime mapper profile for this conversion. Generator-detectable mapping mistakes stop the build, and the generated assignments are available to inspect and debug. For a realistic batch comparison, run option 6 in `Chd.LoadTests`; it maps 1,000 objects with both libraries and reports latency in Grafana. The small BenchmarkDotNet copy test and the load test measure different work, so use the [comparison guide](./Docs/Chd.Mapping.Comparison.md) to choose and interpret them.

A calculated field is one expression. `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` with `Price = 100`, `Tax = 18`, and `Discount = 2` is `116`.

For installation, collection mapping, and compiler diagnostics, see the [Chd.Mapping guide](./Docs/Chd.Mapping.md). The AutoMapper measurements and comparison are covered separately in the [English comparison](./Docs/Chd.Mapping.Comparison.md).

Run the measured sample in Release:

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

## Chd.Logging

[Chd.Logging](https://www.nuget.org/packages/Chd.Logging) writes a method call to a file and to Graylog. You mark the method with `[Logged]`. The build adds the log. One attribute is the whole call.

```bash
dotnet add package Chd.Logging
```

```csharp
[Logged]
public async Task<ActionResult<List<ProductDto>>> GetAll()
{
    var products = await _context.Products.ToListAsync();
    return Ok(products);
}
```

Call `app.UseLogger()` once after the app is built. `LogConfig` names the application, the file, and the Graylog address. In this sample the file is `C:\Temp\logs\chd-pos.txt` and Graylog is `localhost:3335`.

The log entry contains the method name, arguments, result, and elapsed time. The instrumentation is applied at build time, reducing repeated logging calls to a single attribute.

The POS sample puts `[Logged]` on the product actions.

## Chd.Caching

[Chd.Caching](https://www.nuget.org/packages/Chd.Caching) stores a method result in Redis. The next call with the same key returns the stored result.

```bash
dotnet add package Chd.Caching
```

```csharp
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll()

[UnCache("products")]
public async Task<IActionResult> Update(int id, ProductDto dto)
```

Call `app.UseRedis()` once. This sample uses Redis at `localhost:3334`. A miss runs the method and stores the result for 30 seconds. A hit returns that result. Create, update, and delete clear the `products` key.

The POS sample caches the product list this way.

## Chd.Migrations

[Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) versions the database in C#. `Up` applies a change. `Down` removes it. The same classes run on PostgreSQL, SQL Server, Oracle, and SQLite.

Schema changes start at 1. Data changes start at 1000000.

```bash
dotnet add package Chd.Migrations
```

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
    public override void Up()
    {
        Create.Table("Products")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Products");
    }
}

[Migration(1000000, "Mehmet Yoldaş")]
public class DataChanges1 : Migration
{
    public override void Up()
    {
        Insert.IntoTable("Products").Row(new { Name = "Türk Kahvesi" });
    }

    public override void Down()
    {
        Delete.FromTable("Products").Row(new { Name = "Türk Kahvesi" });
    }
}
```

Register the assembly once.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");
```

This sample's PostgreSQL listens on port 3333. `SchemaChanges1` creates the tables. `DataChanges1` inserts Türk Kahvesi, Çay, and Defter. Its version is 1000000.

## Chd.Workflow

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the drawn tree and, on each running request, the copy of that tree from the moment the request opened. The service names an action. The engine takes the matching transition, runs the guard, and runs the handler. The general manager changes the path in Designer. Save writes the database. A request already on the path keeps its own copy.

For the general benefits and operating model, read the [Chd.Workflow guide](./Docs/Chd.Workflow.md). For the code-level comparison of the same purchase flow, see the [English Before/After comparison](./Docs/Chd.Workflow.Purchasing.md). Menu 2 is `Chd.Purchasing`: `Route` chooses the next status. Menu 3 is `Chd.Purchasing.Workflow`: the same screens, and the stored tree chooses the step. Choose General Manager and open Designer.

## Chd.AutoUI

In a company project the first job is the process: how the work moves, and whether the data stays consistent. The small choices on a screen matter less. Chd.AutoUI is built for that. You describe the screen in C#. A plain form and grid come out, and every module gets that same screen. The time that would go into each page stays on the data and on the code around it.

Attributes on the class say which fields are on the form and which columns are on the grid. The API publishes that description. One React package draws it.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
public class ProductDto
{
    [GridColumn(Order = 1)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true)]
    public string Name { get; set; }
}
```

Register the assembly that contains those classes.

```csharp
builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);
```

The React package is [@mehmetyoldas/chd-auto-ui-react](https://www.npmjs.com/package/@mehmetyoldas/chd-auto-ui-react). The NuGet package is [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI).

Set `Chd.Demo.Launcher` as the startup project, press F5, and choose Chd Auto UI. The screen opens at http://localhost:4000.

For the full POS sample, see the [English guide](./AutoUI/Chd.Pos.Api/README.md).

## Chd.Min.IO

[Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) is a complete storage and media layer for .NET on the Amazon S3 protocol. The MinIO SDK and Magick.NET ship inside the package, so storing files and processing images requires no further dependency. Images are processed on the upload stream, in memory, and written straight to the bucket. The raw file a user selects reaches storage already in the format, dimensions, and weight the application asked for, with no temporary file, no second pass, and no separate media service.

Setup is a single line. `app.UseMinIO()` reads the `Minio` section, and from that point `FileUtils` and `ImageUtils` are available wherever the application needs them. The client lifetime, bucket defaults, and content types are already handled, so the project keeps its own architecture and calls storage at the point of use.

**Capabilities**

- **S3 compatibility.** Self-hosted MinIO or any S3-compatible endpoint, with SSL and certificate validation controlled from configuration.
- **Processing on upload.** Output format (automatic, JPEG, PNG, WebP), a kilobyte ceiling the image is reduced to meet, target width and height with or without the aspect ratio, percentage scaling, density, and bit depth, all in one call. Automatic mode keeps transparent PNGs and converts opaque ones to JPEG.
- **Processing on read.** `ImageUtils.Get` serves a stored image by percentage, by pixel size, by ratio such as `16/9`, or as an exact square. One original covers every thumbnail and preview size, and recent results are cached in memory for repeated requests.
- **File operations in one call.** Single and batch upload with prefixes, download with the correct content type, and file names normalized for storage, with the extension preserved.
- **Recoverable changes.** `Update` keeps the previous object under `updated/`, `Delete` keeps it under `deleted/`, and `Remove` deletes it permanently.
- **File server target.** The same upload calls write to a local folder or a network share, which also serves development before a bucket is provisioned.

Menu 4 opens the gallery at http://localhost:3349/. Upload a phone photo with a kilobyte limit, compare the stored size with the original, then open it at 50% and at 16:9. Each button and the call behind it are listed in the [gallery walkthrough](./Gallery/Chd.Gallery.Api/README.md).

## Chd.Mongo.Client

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) gives an application a correctly configured MongoDB connection in one line. `AddMongoDB()` reads the `MongoDB` section, builds the connection string, and registers one shared `MongoClient` together with the `IMongoDatabase`, which is the lifetime the driver itself recommends. The MongoDB driver and its compression libraries are included.

**Capabilities**

- **Convention-based collections.** `GetTable<Note>()` maps a type to the collection of the same name. `GetTable<Note>("notes")` names the collection explicitly when several types share a database.
- **The full driver API.** Each call returns `IMongoCollection<T>`, so filters, projections, indexes, and aggregation are available exactly as the driver documents them.
- **Injection or direct access.** Services can take `IMongoDatabase` through dependency injection, and any other code can reach the same connection through `ConnectionManager`.
- **Schema that follows the product.** A document gains a field the moment the class does, with no migration.

Menu 5 opens the notes screen at http://localhost:3351/. Write one note to the type-named collection and one to the named collection, then edit and delete them. The setup is in the [notes walkthrough](./NoSql/Chd.Notes.Api/README.md).

## Chd.Kafka

[Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) moves follow-up work such as e-mail, stock updates, and indexing out of the HTTP request and onto a Kafka topic with two registrations. Confluent.Kafka is included, and both sides read the `Kafka` section.

**Capabilities**

- **Publishing in one call.** `AddKafkaProducer()` registers a shared `MessageProducer`. `Produce(topic, value)` serializes any object to JSON and publishes it, and the request returns immediately.
- **Consumers as hosted services.** `AddKafkaConsumer<T>(topic)` starts the consumer with the application on its own background thread. The consumer implements `OnMessageDelivered` and receives each message as JSON.
- **Continuous consumption.** Broker errors are reported to `OnErrorOccured` while the consumer keeps reading.
- **Nothing published is lost to startup order.** A consumer resumes from its group position, and on its first start it reads the messages already retained on the topic.

## Chd.MQ

[Chd.MQ](https://www.nuget.org/packages/Chd.MQ) brings typed producers and consumers to RabbitMQ, with the connection built from the `MQ` section. RabbitMQ.Client is included. Jobs with a single owner, such as receipts, warehouse slips, and deferred file processing, go to a queue and run on a worker while the application responds.

**Capabilities**

- **Connection from configuration.** `AddMQ()` registers the connection factory with asynchronous consumer dispatch enabled.
- **Typed publishing.** `AddMQProducer<T>()` registers `Producer<T>`. `SendMessage` publishes the object as JSON to the queue you name, or through an exchange, and returns whether the broker accepted it.
- **One-line sending.** `MQUtils.Send(value)` publishes to the default queue and returns a result with a success flag, with no producer to register.
- **Reliable typed consumers.** `ConsumerBase<T>` declares its queue, deserializes each message into `T`, and calls `ReceiveAction`. A message is acknowledged after processing, and a message that fails is returned to the queue for another attempt.

Menu 6 opens MessageBrokers at http://localhost:3353/. Send the same note through Kafka and through RabbitMQ. Each column fills only when that broker's consumer has received the note, so the screen shows real delivery. The three send paths are in the [MessageBrokers walkthrough](./MessageBrokers/Chd.Dispatch.Api/README.md).

## Chd.Web.Socket

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) adds a real-time channel to an ASP.NET Core application with one registration. Order boards, support desks, and price screens receive changes the moment they happen, and the server can push to every connected client without waiting for a request. websocket-sharp is included, and the socket server runs on its own port beside the API.

**Capabilities**

- **One-line server.** `AddWebSocketServices<T>()` reads `WebSocketConfig` (address, port, endpoint) and starts the server with the application.
- **Connection lifecycle.** Derive from `WebSocketConnectionManager` and override `OnOpen`, `OnMessage`, and `OnClose`. The base class identifies each client by its `token` and tracks who is connected.
- **Broadcast by default.** Every incoming message is delivered to all connected clients, including the sender, so every screen shows the same confirmed line.
- **Server push.** Inject `WebSocketClient` and call `BroadcastMessage` from any controller or service.
- **A simple contract.** Messages are `{ ClientId, Data }` JSON, which any browser or client library can produce.

Menu 7 opens the room at http://localhost:3355/, socket `ws://localhost:6502/room`. Connect Ada and Can, send from one desk, and watch the line arrive on both. Then announce from the API. Docker is not required. The screen is explained in the [room walkthrough](./Socket/Chd.Room.Api/README.md).

## License

MIT. See [LICENSE](LICENSE).

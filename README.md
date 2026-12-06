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
| Product photos and attachments become a second project | Store, shrink, and read them through one MinIO path, including a folder when the bucket is not ready | Media gallery |
| A draft or a log grows a field faster than a table can | Open MongoDB once and keep the document on the collection of its type | NoSQL notes |
| Mail, stock, and invoice sit inside the request the user is waiting on | Leave that work on Kafka or RabbitMQ and return the page | MessageBrokers |
| A live screen refreshes on a timer and always feels late | One open socket, so everyone still there hears the next sentence | WebSocket room |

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

**Media gallery** is menu 4, [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO). Upload a phone photo and the stored file is already smaller. Open it at another size without keeping five copies. A bad replace still has the previous file. The screen is http://localhost:3349/, the API is http://localhost:3348/, the MinIO console is http://localhost:9011/ (`minioadmin` / `minioadmin`, bucket `gallery`). Why each button exists is in the [gallery walkthrough](Gallery/Chd.Gallery.Api/README.md).

**NoSQL notes** is menu 5, [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client). A note gains a field without a migration, and the API does not repeat the Mongo client, the connection string, and the database in every service. The screen is http://localhost:3351/, the API is http://localhost:3350/, MongoDB is on port 27018 (`mongoadmin` / `mongoadmin`, database `notes`). The setup is in the [notes walkthrough](NoSql/Chd.Notes.Api/README.md).

**MessageBrokers** is menu 6, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). The page returns as soon as the note is handed off. Mail, stock, or a receipt can run after that, on Kafka when many services should hear it, on RabbitMQ when one worker should take it. The screen is http://localhost:3353/, the API is http://localhost:3352/, Kafka is on port 9094, RabbitMQ is on port 5673 (`rabbitadmin` / `rabbitadmin`, management at http://localhost:15673/). The two choices are in the [MessageBrokers walkthrough](MessageBrokers/Chd.Dispatch.Api/README.md).

**WebSocket room** is menu 7, [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket). Two people stay connected. One sentence shows up for both without a refresh timer. The API can speak first, so a price or a warning does not wait for the browser to ask. The screen is http://localhost:3355/, the API is http://localhost:3354/, the socket is `ws://localhost:6502/room`. Docker is not required. What you are looking at is in the [room walkthrough](Socket/Chd.Room.Api/README.md).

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
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | Ship product photos and attachments without an S3 project, a thumbnail job, and a disk fallback written by hand | [Media gallery](Gallery/Chd.Gallery.Api/README.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | Keep flexible documents in MongoDB without copying the client and the connection into every API | [NoSQL notes](NoSql/Chd.Notes.Api/README.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | Finish the web request and let other services hear the event on a topic | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | Hand a typed job to one worker and return the page before the slow part runs | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | Replace the refresh timer with a connection that is still open when the next sentence arrives | [WebSocket room](Socket/Chd.Room.Api/README.md) |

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

A product photo usually becomes its own project. Someone adds an S3 client, someone else adds an image library, a third job builds thumbnails overnight, and local development still needs a folder because the bucket is not there yet. The original from the phone stays in storage because shrinking it was a later task. [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) is that path in one package, on MinIO you run yourself.

`UseMinIO` reads the `Minio` section. An image upload can be limited by size, width, and format on the way in, so the stored object is the one you can afford to keep. A later view can ask for a smaller read. A video or a PDF goes up as the file the user chose. The same calls write to a folder beside the API, which is how you develop before the bucket exists. Replace keeps the previous object, so a bad upload is recoverable. Delete can keep a copy, or remove the object when you mean it.

Menu 4 opens the gallery at http://localhost:3349/. Upload one photo and compare what landed with what you selected. The buttons and the calls behind them are in the [gallery walkthrough](./Gallery/Chd.Gallery.Api/README.md).

## Chd.Mongo.Client

A note, a draft, or an activity log gains a field because the product changed this week. A new column and a migration for that field is the expensive way to keep up. The MongoDB driver will store the document, and then every API copies the client, the connection string, the database, and the collection name. [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) keeps that setup in one place.

`AddMongoDB` reads the `MongoDB` section and registers the server. `GetTable<Note>()` is the collection named after the class. `GetTable<Note>("notes")` is the collection you name when several types share a database. Insert, replace, and delete stay on the driver, so the package does not invent a second query language. What you stop repeating is the connection.

Menu 5 opens the notes screen at http://localhost:3351/. Add a note, change it, remove it. The connection and the two collection choices are in the [notes walkthrough](./NoSql/Chd.Notes.Api/README.md).

## Chd.Kafka

The request that saves an order is also sending mail, moving stock, and writing the invoice. The user waits for the slowest of those. Moving them out means a producer, a consumer process, JSON, and a topic, and that setup is large enough that the work stays inside the request. [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) is the small version of that move: the API publishes an object, a consumer class runs when the message arrives, and the page can return.

`AddKafkaProducer` and `AddKafkaConsumer<T>(topic)` read the `Kafka` section. `MessageProducer.Produce` hands the object to the topic. `OnMessageDelivered` is where your code continues. A broker error hits `OnErrorOccured` and the loop stays up. When the consumer starts, messages still sitting on the topic are delivered too, so a restart can pick up what it missed.

## Chd.MQ

Some work has one owner. A receipt, a warehouse slip, a file that should be processed later. RabbitMQ is the right queue, and the client still asks you to build the connection, the channel, the queue, and the serializer before the first message. [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) starts from the settings you already have and gives you a typed send and a typed consumer.

`AddMQ` reads the `MQ` section. `Producer<T>.SendMessage` addresses a queue. `MQUtils.Send` is the short path when the job has no special queue. `ReceiveAction` is the method that runs on the worker. The site returns. The slow part runs there.

Menu 6 opens MessageBrokers at http://localhost:3353/. Send the same note both ways. Kafka is the column for an event several listeners can hear. RabbitMQ is the column for a job one worker takes. The screen shows the note when that side has actually received it. The three sends are in the [MessageBrokers walkthrough](./MessageBrokers/Chd.Dispatch.Api/README.md).

## Chd.Web.Socket

A board that reloads every few seconds is always a step behind the person who just acted. Building the socket yourself means the handshake, the list of who is still connected, and the rule for who hears the next sentence, before the product behavior exists. [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) starts that server from configuration. Anyone who is still connected hears the sentence. The server can speak first, so a price change or a warning does not wait for the browser to ask.

`AddWebSocketServices<RoomSocket>` reads `WebSocketConfig` and leaves the socket open. A browser send is delivered to every open connection. `BroadcastMessage` is the API doing the same thing. The line shows up because it came back over the open socket, which is how you know both sides are really on it.

Menu 7 opens the room at http://localhost:3355/, socket `ws://localhost:6502/room`. Connect Ada and Can on one page and send once. Open a second window if you want a third person. Docker is not required. The screen is explained in the [room walkthrough](./Socket/Chd.Room.Api/README.md).

## License

MIT. See [LICENSE](LICENSE).

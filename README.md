# Chd.Tutorials

Lessons for the CHD libraries. Each section shows the call, then the project that runs it. Longer pages are linked from the section.

## Contents

- [Run](#run)
- [Libraries](#libraries)
- [Chd.Coordination](#chdcoordination)
- [Chd.Mapping.Roslyn](#chdmappingroslyn)
- [Chd.Logging](#chdlogging)
- [Chd.Caching](#chdcaching)
- [Chd.Migrations](#chdmigrations)
- [Chd.Workflow](#chdworkflow)
- [Chd.AutoUI](#chdautoui)
- [License](#license)

## Run

Two projects are meant to be started. In Visual Studio, right-click one of them, choose **Set as Startup Project**, and press F5.

| Startup project | What happens |
|---|---|
| `Chd.Demo.Launcher` | A menu lists the demos. The chosen demo starts its API and its screen, then the browser opens. |
| `Chd.LoadTests` | A menu lists the load tests. The chosen test runs and Grafana shows that test. |

`Chd.Demo.Launcher` choices:

1. Workflow opens http://localhost:5088.
2. Chd Auto UI opens http://localhost:4000. The API listens on http://localhost:5218.
3. Workflow Before Implementing Demo opens http://localhost:3337. The API listens on http://localhost:3336 and keeps its own SQLite file. It does not use Docker.
4. Workflow After Implementing Demo opens http://localhost:3339. The API listens on http://localhost:3338 and stores the purchase workflow in `chd_purchasing_workflow` on the same PostgreSQL server.

Both demos use one PostgreSQL server on port 3333. Workflow keeps its data in `chd_workflow_sample`. Chd Auto UI keeps its data in `chd_pos`. The server and the missing database are created when the demo starts. Docker Desktop has to be running. The POS demo starts Redis on port 3334 and sends Graylog events to port 3335.

`Chd.LoadTests` opens Grafana at http://localhost:3000. Coordination and the load tests need Redis:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

## Libraries

| Library | Lesson | Package |
|---|---|---|
| Chd.Coordination | A shared Redis lock, a one-time call, and a saga | [NuGet](https://www.nuget.org/packages/Chd.Coordination) |
| Chd.Mapping.Roslyn | A conversion written by the compiler | [NuGet](https://www.nuget.org/packages/Chd.Mapping.Roslyn) |
| Chd.Logging | One attribute writes the call to a file and to Graylog | [NuGet](https://www.nuget.org/packages/Chd.Logging) |
| Chd.Caching | One attribute stores the result in Redis | [NuGet](https://www.nuget.org/packages/Chd.Caching) |
| Chd.Migrations | Schema and data versions in C#, with Up and Down | [NuGet](https://www.nuget.org/packages/Chd.Migrations) |
| Chd.Workflow | A workflow you can draw, start, and approve | [NuGet](https://www.nuget.org/packages/Chd.Workflow) |
| Chd.AutoUI | A standard screen, so the time stays on the data | [NuGet](https://www.nuget.org/packages/Chd.AutoUI) |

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
cd Chd.Coordination.Examples
dotnet run
```

The same calls are covered by `dotnet test` in `Chd.UnitTest`. The full lesson is [Docs/Chd.Coordination.md](./Docs/Chd.Coordination.md).

## Chd.Mapping.Roslyn

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) maps two objects. You mark the DTO with `[MapTo]`. Both classes are `partial`. The build writes an implicit operator each way, so one object is assigned to the other.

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

The same copy is the assignment. Same-named properties move. A name that does not exist fails the build.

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

The operator is those assignments, written at build time. The running program calls that operator. The time is the time of the assignments you would have written. There is no speed difference.

A calculated field is one expression. `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` with `Price = 100`, `Tax = 18`, and `Discount = 2` is `116`.

The lesson, with installation, lists, and compiler errors:

- [English](./Docs/Chd.Mapping.md)
- [Türkçe](./Docs/Chd.Mapping.tr.md)

The AutoMapper comparison, kept separate from the lesson:

- [English](./Docs/Chd.Mapping.Comparison.md)
- [Türkçe](./Docs/Chd.Mapping.Comparison.tr.md)

Run the measured sample in Release:

```bash
cd Chd.Mapping.Bechmark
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

The log contains the method, the arguments, the result, and the elapsed time. Those lines are written at build time. The running method is the same call. There is no speed difference.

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

The lesson, including when to use it and what a later change costs:

- [Türkçe](./Docs/Chd.Workflow.md)
- [English](./Docs/Chd.Workflow.Purchasing.md)

The purchase code before and after is [Türkçe](./Docs/Chd.Workflow.Purchasing.tr.md). Menu 3 is `Chd.Purchasing`: `Route` chooses the next status. Menu 4 is `Chd.Purchasing.Workflow`: the same screens, and the stored tree chooses the step. Choose General Manager and open Designer.

Set `Chd.Demo.Launcher` as the startup project, press F5, and choose Workflow. The screen opens at http://localhost:5088. Sample notes are [Workflow/Chd.Workflow.Sample/README.md](./Workflow/Chd.Workflow.Sample/README.md).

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

The POS sample is the full write-up:

- [English](./Chd.Pos.Api/README.md)
- [Türkçe](./Chd.Pos.Api/README.tr.md)

## License

MIT. See [LICENSE](LICENSE).

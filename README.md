# Chd.Tutorials

Lessons for the CHD libraries. Each section shows the call, then the project that runs it. Longer pages are linked from the section.

## Contents

- [Run](#run)
- [Libraries](#libraries)
- [Chd.Coordination](#chdcoordination)
- [Chd.Mapping](#chdmapping)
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

Both demos use one PostgreSQL server. Workflow keeps its data in `chd_workflow_sample`. Chd Auto UI keeps its data in `chd_pos`. The server and the missing database are created when the demo starts. Docker Desktop has to be running.

`Chd.LoadTests` opens Grafana at http://localhost:3000. Coordination and the load tests need Redis:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

## Libraries

| Library | Lesson | Package |
|---|---|---|
| Chd.Coordination | A shared Redis lock, a one-time call, and a saga | [NuGet](https://www.nuget.org/packages/Chd.Coordination) |
| Chd.Mapping.Roslyn.Advanced | A conversion written by the compiler | [NuGet](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced) |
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

## Chd.Mapping

The package is a source generator. You mark a `partial` class with `[MapTo]`. The compiler adds the conversion. You assign one object to the other type.

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

```csharp
using Chd.Mapping.Abstractions;

[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }
}

OrderEntity entity = dto;
```

Properties with the same name are copied. `[MapProperty]` is a C# expression for one property. With `Price = 100`, `Tax = 18`, and `Discount = 2`, that expression is `116`. After a build, open the generated file under `Generated` and read the assignment. That file is the mapping.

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

## Chd.Workflow

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the definition and the running instance. Set `Chd.Demo.Launcher` as the startup project, press F5, and choose Workflow. The screen opens at http://localhost:5088.

Three flows are ready to click:

- Leave. An employee submits days and a reason. A manager approves or rejects.
- Purchase. Amounts under 10,000 go to a manager. 10,000 and above go to finance.
- Support. High priority goes to a supervisor. The rest goes to operations.

The lesson is [Docs/Chd.Workflow.md](./Docs/Chd.Workflow.md). Sample notes are [Workflow/Chd.Workflow.Sample/README.md](./Workflow/Chd.Workflow.Sample/README.md).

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

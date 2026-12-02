# Chd.Mapping vs AutoMapper: map with a direct assignment, validate at build time

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

Copying fields between a DTO and an entity by hand is easy at first. As the DTO changes, however, you must keep both directions, calculated values, and any separate mapping profile in sync. Chd.Mapping generates the copy during compilation; at the call site you write `OrderEntity entity = dto`. The generated C# is part of the application: this conversion does not look up a runtime profile or search for properties through reflection. Mapping issues the generator can detect appear during the build, and you can inspect the generated code with F12.

This page covers two different tests: a short BenchmarkDotNet test that copies same-named properties, and option 6 in `Chd.LoadTests`, which maps batches of 1,000 objects. In the load test, both implementations also calculate the same two destination fields.

## Where is a mapping rule checked: at build time or at runtime?

You write the net total like this:

```csharp
[MapProperty("Price * (Tax + 100) / 100 - Discount")]
public decimal NetTotal { get; set; }
```

`[MapProperty]` stays on the DTO property that receives the value; the expression uses members from the source entity. The generator reports a build error if it detects an unknown source member such as `Pricee`.

Leave a parenthesis unclosed, or write something that is not C#, and the result is the same. The build stops. You do not have to run the program to see it.

In AutoMapper, a one-property mapping can be written directly:

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price));
```

Here `NetTotal` receives `Price`. If the intended value is calculated, put the same formula in the lambda; a fair performance comparison must perform the same conversion on both sides. A typed lambda such as `s => s.Pricee` is checked by the C# compiler. If you give the destination member name as a string, the compiler cannot validate it against `OrderDto`:

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember("NetTotall", o => o.MapFrom(s => s.Price));
```

AutoMapper's `AssertConfigurationIsValid()` can validate the profile in a test before release.

| While writing the expression | AutoMapper | Chd.Mapping |
|---|---|---|
| A wrong name such as `Pricee` | Lambda expressions are compiler-checked; string-based names need configuration validation | The build stops and the word is marked |
| A broken expression | A string is not compiler-checked; validate the configuration | The build stops |
| Where you see it | In typed expressions at compile time, or in string configuration validation | On the attribute, while compiling |

The short benchmark figures come from `Chd.Mapping.Bechmark` in CHD Tutorials; the separate load-test section describes option 6 in `Chd.LoadTests`. Neither measures a complete production API. The BenchmarkDotNet results describe that sample and machine; run the commands below to measure your own environment.

## What is being measured?

In the short BenchmarkDotNet test, both methods copy the same-named properties from `OrderDto` to `OrderEntity`; calculated expressions are not part of that measurement. In load-test option 6, both methods map `OrderEntity` to `OrderDto` and calculate `NetTotal` and `StatusText`. Neither test measures full application, database, network, or end-to-end request latency.

## Where mapping rules live

AutoMapper defines mappings in a profile and applies them through `IMapper.Map`. If a DTO field, destination member, or calculation changes, review the profile alongside the type definitions. `AssertConfigurationIsValid()` can catch invalid AutoMapper configuration in tests before release; it is a useful safeguard, not something to skip.

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember(d => d.NetTotal,
        o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText,
        o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));
```

With Chd.Mapping, same-named members need no extra rules. When a value is calculated, put its expression on the property receiving that value. You can see the rule where the value is defined instead of looking it up in a separate profile. With either library, tests should verify that business rules produce the intended values.

## Keep the calculation on the DTO

Put `[MapProperty]` on the property that receives the calculated value. In this example the properties and expressions stay on the DTO; they run when converting an `OrderEntity` to an `OrderDto`. Converting the DTO to the entity copies same-named values directly.

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; } = string.Empty;
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal NetTotal { get; set; }
    public bool IsActive { get; set; }
    public string StatusText { get; set; } = string.Empty;
}

OrderDto dto = entity;
```

The expressions remain on the DTO; you do not need to move them to the entity. The generator produces ordinary C# that runs in the application:

```csharp
public static implicit operator OrderDto(OrderEntity entity)
{
    return new OrderDto
    {
        Price = entity.Price,
        Tax = entity.Tax,
        Discount = entity.Discount,
        NetTotal = entity.Price * (entity.Tax + 100) / 100 - entity.Discount,
        IsActive = entity.IsActive,
        StatusText = entity.IsActive ? "Active" : "Passive"
    };
}
```

Use F12 on `OrderDto dto = entity` to open the generated code, or step into it with F11. The conversion does not need a separate mapper call or profile lookup.

## Reproduce the benchmark

The benchmark project is part of [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). It targets .NET 8 and pins the BenchmarkDotNet, AutoMapper, and Chd.Mapping package versions in `Chd.Mapping.Bechmark.csproj`. Both implementations copy the same named properties; calculated-property rules are excluded from the timing.

Install Git and the .NET 8 SDK, then run these commands in PowerShell:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

The first run restores NuGet packages automatically. BenchmarkDotNet builds and runs both the single-object and 20-item collection benchmarks. Results are printed in the console and written under `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`. Re-run on the target machine; timings vary with CPU, runtime, power mode, and background load.

## Load test: option 6 in Chd.LoadTests

Each iteration maps the same 1,000 `OrderEntity` objects to `OrderDto`, first with Chd.Mapping and then with AutoMapper. Both calculate `NetTotal` with the same formula and `StatusText` with the same condition. Before the timed run, the test verifies that the mapped values match; the AutoMapper profile and first mappings are also prepared outside the measured interval.

In Visual Studio, set `Chd.LoadTests` as the startup project, press F5, and select **6**. The test runs for 20 seconds each at 1, 2, and 4 concurrent copies. Open the [Mapping dashboard](http://localhost:3000/d/chd-mapping) in Grafana. The **p95 slowdown (AutoMapper / CHD)** panel shows the p95 duration ratio over a rolling two-minute window; allow the dashboard to refresh before reading it.

The roughly 9x difference you previously saw came from the earlier test configuration: AutoMapper calculated two fields, while Chd.Mapping copied them in the DTO-to-entity direction. That was a real measurement of those two configurations, but it did not isolate the mapper speed for equivalent work. This version calculates both fields in both implementations. We should report its ratio only after running this version. The 4.7x and 4.5x figures in the BenchmarkDotNet section are from separate same-named-property copy tests.

## Benchmark results

These results are from one BenchmarkDotNet run on Windows 11, .NET SDK 11.0.100, .NET 8.0.34, and AMD Ryzen AI 9 HX 370. Benchmark your own environment to compare its results.

### Single object

```
| Method      | Mean     | Allocated |
|------------ |---------:|----------:|
| Chd.Mapping | 11.92 ns | 112 B |
| AutoMapper  | 55.54 ns | 112 B |
```

In this run, the single-object mapping call took about 4.7x less time with Chd.Mapping. This is a result from this sample and machine, not a performance promise for an entire application.

### Collection (20 objects)

```
| Method      | Mean        | Allocated |
|------------ |------------:|----------:|
| Chd.Mapping | 265.2 ns    | 2.4 KB |
| AutoMapper  | 1,190.2 ns  | 2.4 KB |
```

The collection row measures mapping all 20 objects in one call. Chd.Mapping took about 4.5x less time in this run. Run the command above to see results for your own machine.

## Compile-time checks

The generator reports mapping errors it can recognize during the build.

### AutoMapper: string-based member names are not compiler-checked

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember("NetTotall", // Typo in a string
        o => o.MapFrom(s => s.Price));

// The C# compiler cannot compare this string with OrderDto members.
// Validate the AutoMapper configuration to catch invalid member names.
```

### Chd.Mapping: a compile error

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")] // The source has Price, not Pricee
    public decimal NetTotal { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
}

// The generator cannot find Pricee on the source type.
// The build fails.
```

## What changes in day-to-day development?

When a DTO gains a property or a name changes, hand-written mapping code can leave one direction or one profile out of date. Chd.Mapping generates same-named assignments. A calculated rule stays on the property receiving the value.

The call site is a normal assignment instead of a separate service call:

```csharp
OrderEntity entity = dto;
```

For this conversion, you do not add `IMapper` registration or runtime profile lookup. The generated assignments are visible C# you can open with F12 and step through in the debugger. Mapping problems the generator recognizes, such as a missing source member in an expression, stop the build instead of waiting for a request to exercise that path. You still need tests to verify that the business rule itself is correct.

Chd.Mapping fits when both types and their mapping rules are known at compile time. AutoMapper may be a better fit when types or rules must be selected dynamically, or an application already relies on its profiles and ecosystem.

## Move an existing mapping

Install the package, mark the DTO with `[MapTo]`, then replace the mapper call for that pair with an assignment:

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

```csharp
// Before
var entity = _mapper.Map<OrderEntity>(dto);

// After
OrderEntity entity = dto;
```

Same-named properties are generated automatically. Keep the AutoMapper profile and DI registration if other mappings still use them; remove only setup that has become unused. Put any `[MapProperty]` rule on the type and property that receive the calculated value, preserving the intended conversion direction.

## When to choose each approach

Choose Chd.Mapping when both types and their mapping rules are known at compile time and you want generated assignments, code you can inspect, and supported errors reported during the build. It avoids runtime mapper setup for that conversion.

AutoMapper may suit you better when mapping types or rules must be selected dynamically, or an application already depends on its profiles and ecosystem.

## Resources

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [Benchmark source in CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

Measurement environment: Windows 11, .NET 8.0.34, AMD Ryzen AI 9 HX 370; AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1, and BenchmarkDotNet 0.15.8. The benchmark tables above contain the measured values; use the commands on this page to reproduce them on your own machine.

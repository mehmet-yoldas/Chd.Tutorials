# Chd.Mapping vs AutoMapper: map with a direct assignment, validate at build time

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

Copying fields between a DTO and an entity by hand is easy at first. As the DTO changes, however, you must keep both directions, calculated values, and any separate mapping profile in sync. Chd.Mapping generates the copy during compilation; at the call site you write `OrderEntity entity = dto`. The generated C# is part of the application: this conversion does not look up a runtime profile or search for properties through reflection. Mapping issues the generator can detect appear during the build, and you can inspect the generated code with F12.

This page covers the single-object and 20-object copy benchmarks in BenchmarkDotNet, plus option 6 in `Chd.LoadTests`. Both benchmarks copy the same-named properties from `OrderDto` to `OrderEntity`. The load test observes the same conversion in batches of 1,000 at different concurrency levels; it is a separate measurement and should not be read as the same benchmark.

## Contents

- [Where is a mapping rule checked?](#where-is-a-mapping-rule-checked-at-build-time-or-at-runtime)
- [Where mapping rules live](#where-mapping-rules-live)
- [Keep the calculation on the DTO](#keep-the-calculation-on-the-dto)
- [What is being measured?](#what-is-being-measured)
- [Reproduce the benchmark](#reproduce-the-benchmark)
- [Run the 1,000-item load test](#run-the-1000-item-load-test)
- [Benchmark results](#benchmark-results)
- [Compile-time checks](#compile-time-checks)
- [What changes in day-to-day development?](#what-changes-in-day-to-day-development)
- [Move an existing mapping](#move-an-existing-mapping)
- [When to choose each approach](#when-to-choose-each-approach)
- [Resources](#resources)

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

Here `NetTotal` receives `Price`. If the intended value is calculated, put the same formula in the lambda. The typed lambda lets the C# compiler check source and destination members. You can also validate the AutoMapper profile in a test with `AssertConfigurationIsValid()` to catch unmapped or invalid destination members.

| While writing the expression | AutoMapper | Chd.Mapping |
|---|---|---|
| Selecting source or destination members | Typed lambdas are compiler-checked | Mapping rules are checked during the build |
| Invalid expression | The C# compiler reports an error | The generator stops the build for errors it recognizes |
| A destination member is left unmapped | Can be caught in tests with `AssertConfigurationIsValid()` | Mapping errors checked by the generator appear during the build |

`[MapProperty]` takes a text expression; the generator parses and validates the expressions it supports during compilation. This is a different authoring model from AutoMapper's typed `MapFrom` lambda, which is checked by the C# compiler. For same-named properties, the benchmark uses AutoMapper's `CreateMap<OrderDto, OrderEntity>()` convention mapping; it does not use a string-based member selector or a calculated-property mapping.

The short benchmark figures come from `Chd.Mapping.Bechmark` in CHD Tutorials; the separate load-test section describes option 6 in `Chd.LoadTests`. Neither measures a complete production API. The BenchmarkDotNet results describe that sample and machine; run the commands below to measure your own environment.

## What is being measured?

Both the short BenchmarkDotNet test and load-test option 6 copy same-named properties from `OrderDto` to `OrderEntity`. The load-test DTOs are prepared before measurement; `NetTotal` and `StatusText` are copied as existing values, not calculated during mapping. Neither test measures full application, database, network, or end-to-end request latency.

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

The benchmark project is part of [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Benchmarks/Chd.Mapping.Bechmark). It targets .NET 8 and pins the BenchmarkDotNet, AutoMapper, and Chd.Mapping package versions in `Chd.Mapping.Bechmark.csproj`. Both implementations copy the same named properties; calculated-property rules are excluded from the timing.

Install Git and the .NET 8 SDK, then run these commands in PowerShell:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Benchmarks\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

The first run restores NuGet packages automatically. BenchmarkDotNet builds and runs both the single-object and 20-item collection benchmarks. Results are printed in the console and written under `Benchmarks\Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`. The source prepares DTOs and the AutoMapper instance in `GlobalSetup`, outside the timed methods; dependency-injection and profile-construction costs are not included. The timed operation is mapping already-prepared objects. Re-run on the target machine; timings vary with CPU, runtime, power mode, and background load.

## Run the 1,000-item load test

Each iteration maps the same 1,000 `OrderDto` objects to `OrderEntity`, first with Chd.Mapping and then with AutoMapper. `NetTotal` and `StatusText` are populated in the DTOs before measurement and copied as ordinary properties; neither mapper calculates them during conversion. The test compares the first conversion results, and the AutoMapper profile is prepared before the timed run.

1. Start Docker Desktop. The metrics and Grafana dashboard need the monitoring services; `Chd.LoadTests` tries to start the monitoring stack if it is not already running.
2. In Visual Studio, right-click `Chd.LoadTests` and select **Set as Startup Project**.
3. Select the **Release** configuration in the toolbar and press F5.
4. Select **6** from the console menu. The scenario runs for 20 seconds at each concurrency level: 1, 2, and 4 copies.
5. Open the [Grafana Mapping dashboard](http://localhost:3000/d/chd-mapping) (`admin` / `admin`) and view **p95 slowdown (AutoMapper / CHD)**. NBomber writes its reports to the repository-root `reports` folder.

Without Docker, the test's metrics and Grafana dashboard are unavailable. The next section explains what the panel's p95 ratio measures and its limitations.

For each observation, the test measures the total time for 1,000 conversions and divides by 1,000 before recording the per-item average in a histogram. The panel calculates the p95 ratio of those observations; it is not the p95 of 1,000 individual mapping calls. The scenario also always measures Chd.Mapping first and AutoMapper second, while the two-minute dashboard window combines the 1-, 2-, and 4-copy stages. This is useful for observing behavior under load, but it is not by itself a tightly controlled mapper benchmark; the displayed ratio can change as the window changes.

The two Release runs used `Chd.LoadTests` on .NET 10 with Chd.Mapping.Roslyn 10.0.0 and AutoMapper 16.3.0. The panel's p95 ratio was **5.97x** and **6.53x** (a **6.25x**, approximately **6.3x**, mean across those two runs). Do not combine this with the single-object or 20-object BenchmarkDotNet results, which use .NET 8 and Chd.Mapping.Roslyn 8.1.1; these are different measurement setups and package versions. Treat the load-test figures as a limited observation from this environment, not a general performance claim.

## Benchmark results

These results are from one BenchmarkDotNet run on Windows 11, .NET SDK 11.0.100, .NET 8.0.34, and AMD Ryzen AI 9 HX 370. Benchmark your own environment to compare its results.

### Single object

```
| Method      | Mean     | Allocated |
|------------ |---------:|----------:|
| Chd.Mapping | 11.92 ns | 112 B |
| AutoMapper  | 55.54 ns | 112 B |
```

In this run, AutoMapper's mean time for one object was about **4.7x** Chd.Mapping's. Both methods allocated 112 B. This describes the mapping call in this sample and on this machine, not total application performance.

### Collection (20 objects)

```
| Method      | Mean        | Allocated |
|------------ |------------:|----------:|
| Chd.Mapping | 265.2 ns    | 2.4 KB |
| AutoMapper  | 1,190.2 ns  | 2.4 KB |
```

The collection row measures mapping all 20 objects in one call. AutoMapper's mean time was about **4.5x** Chd.Mapping's in this run; both allocated 2.4 KB. This 20-object result is not the 1,000-item load test. Run the command above to compare on your own machine.

## Compile-time checks

The generator reports mapping errors it can recognize during the build.

### AutoMapper: typed mappings and profile validation

In the `ForMember(d => d.NetTotal, ...)` example above, a typed lambda selects the destination property, and the C# compiler checks the source and destination members. You can additionally use `AssertConfigurationIsValid()` in a test to detect incomplete or invalid mappings.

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

For this conversion, Chd.Mapping does not require an `IMapper` registration or runtime profile lookup; the generated assignments are ordinary C# you can open with F12 and step through in the debugger. AutoMapper uses its configured profile through `IMapper`; its typed lambdas are compiler-checked, and `AssertConfigurationIsValid()` can be run in tests to catch configuration issues. Chd.Mapping reports supported mapping-expression issues during the build. With either approach, tests must verify that the business rule produces the intended result.

Chd.Mapping fits when both types and their mapping rules are known at compile time. AutoMapper may be a better fit when types or rules must be selected dynamically, or an application already relies on its profiles and ecosystem.

## Move an existing mapping

Install the package, mark the DTO with `[MapTo]`, then replace the mapper call for that pair with an assignment:

```bash
dotnet add package Chd.Mapping.Roslyn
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

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [Benchmark source in CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Benchmarks/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

Measurement environment: Windows 11, .NET 8.0.34, AMD Ryzen AI 9 HX 370; AutoMapper 16.3.0, Chd.Mapping.Roslyn 8.1.1, and BenchmarkDotNet 0.15.8. The benchmark tables above contain the measured values; use the commands on this page to reproduce them on your own machine.

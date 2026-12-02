# Chd.Mapping vs AutoMapper: map with a direct assignment, validate at build time

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

Instead of copying every DTO and entity field by hand or maintaining a separate profile, Chd.Mapping generates the conversion during compilation. At the call site you write `OrderEntity entity = dto`. Generator-detectable mapping errors appear during the build, and you can inspect the resulting C# code.

In the CHD Tutorials benchmark, a single-object mapping call took about 4.7x less time with Chd.Mapping; mapping a collection of 20 took about 4.5x less time. The benchmark setup and reproduction steps are below.

## Where is a mapping rule checked: at build time or at runtime?

You write the net total like this:

```csharp
[MapProperty("Price * (Tax + 100) / 100 - Discount")]
public decimal NetTotal { get; set; }
```

This is a C# expression checked during compilation. `[MapProperty]` is placed on the destination property; on this `OrderDto`, it is used when mapping from the entity back to the DTO. A name such as `Pricee` that does not exist on the source type causes a build error.

Leave a parenthesis unclosed, or write something that is not C#, and the result is the same. The build stops. You do not have to run the program to see it.

In AutoMapper the same formula as a lambda is checked: the compiler sees `s.Pricee`. If the formula is a string, or the destination member name is a string, the project still compiles:

```csharp
.ForMember("NetTotall", o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
```

The C# compiler cannot check that string against `OrderEntity`. AutoMapper's `AssertConfigurationIsValid()` can validate the profile in a test before release.

| While writing the expression | AutoMapper | Chd.Mapping |
|---|---|---|
| A wrong name such as `Pricee` | Lambda expressions are compiler-checked; string-based names need configuration validation | The build stops and the word is marked |
| A broken expression | A string is not compiler-checked; validate the configuration | The build stops |
| Where you see it | In typed expressions at compile time, or in string configuration validation | On the attribute, while compiling |

This comparison uses the mapping types and benchmark code in the CHD Tutorials repository's `Chd.Mapping.Bechmark` project. Performance figures below are outputs from that BenchmarkDotNet project, not estimates or measurements of a complete production API. They describe this sample and machine; run the commands below to measure your own environment.

## What is being measured?

Both methods map same-named properties from `OrderDto` to `OrderEntity`. Values such as `NetTotal` are set before the timed call; calculated expressions are not part of this benchmark. AutoMapper's profile is prepared before timing. The measured result is a warmed mapping call, not application, database, network, or end-to-end request latency.

## Two mapping models

AutoMapper defines mappings in a profile and applies them through `IMapper.Map` at runtime. The profile is prepared in advance and reused.

Chd.Mapping generates ordinary C# conversion code during compilation. The call site is a typed assignment, and generator-detectable errors are reported during the build. The benchmark compares copying same-named properties; calculated-property rules are not part of the timing.

### AutoMapper keeps the mapping profile separate

The profile below illustrates the configuration style; the benchmark itself measures copying same-named properties.

```csharp
// AutoMapper mapping profile
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText, o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));

// You now maintain THREE places:
// 1. OrderDto
// 2. OrderEntity
// 3. This mapping config
```

String-based member names are not checked against the destination type by the C# compiler; configuration validation can catch an invalid name.

### Validate the AutoMapper profile

Use `AssertConfigurationIsValid()` in tests to catch invalid AutoMapper configuration before release. Chd.Mapping reports mapping errors it can identify as build errors. Tests for business-rule correctness remain important with either approach.

## Chd.Mapping: the mapping is generated C#

Mark the source DTO with `[MapTo]`. Same-named fields need no extra rules. For a calculated destination field, put `[MapProperty]` on the property that receives the value.

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public bool IsActive { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; }
}

OrderEntity entity = dto;
```

At compilation, Chd.Mapping generates ordinary C# like this:

```csharp
public static implicit operator OrderEntity(OrderDto dto)
{
    return new OrderEntity
    {
        Price = dto.Price,
        Tax = dto.Tax,
        Discount = dto.Discount,
        NetTotal = dto.Price * (dto.Tax + 100) / 100 - dto.Discount,
        IsActive = dto.IsActive,
        StatusText = dto.IsActive ? "Active" : "Passive"
    };
}
```

This is the mapping that runs. Open it with F12 or step through it with F11; there is no separate mapper call or profile lookup for the conversion.

## Reproduce the benchmark

The benchmark project is part of [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). It targets .NET 8 and pins the BenchmarkDotNet, AutoMapper, and Chd.Mapping package versions in `Chd.Mapping.Bechmark.csproj`. Both implementations copy the same named properties; calculated-property rules are excluded from the timing.

Install Git and the .NET 8 SDK, then run these commands in PowerShell:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

The first run restores NuGet packages automatically. BenchmarkDotNet builds and runs both the single-object and 20-item collection benchmarks. Results are printed in the console and written under `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`. Re-run on the target machine; timings vary with CPU, runtime, power mode, and background load.

## Benchmark results

These results are from one BenchmarkDotNet run on Windows 11, .NET SDK 11.0.100, .NET 8.0.34, and AMD Ryzen AI 9 HX 370. Benchmark your own environment to compare its results.

### Single object

```
| Method      | Mean     | Allocated |
|------------ |---------:|----------:|
| Chd.Mapping | 11.92 ns | 112 B |
| AutoMapper  | 55.54 ns | 112 B |
```

Chd.Mapping's single-object call took about 4.7x less time in this run. The one-million-call equivalent, expressed in milliseconds, is shown below.

### Collection (20 objects)

```
| Method      | Mean        | Allocated |
|------------ |------------:|----------:|
| Chd.Mapping | 265.2 ns    | 2.4 KB |
| AutoMapper  | 1,190.2 ns  | 2.4 KB |
```

The collection row measures mapping all 20 objects in one call. Chd.Mapping took about 4.5x less time in this run. Run the command above to see results for your own machine.

## Compile-time safety

A broken map does not leave the build.

### AutoMapper: string-based member names are not compiler-checked

```csharp
CreateMap<OrderDto, OrderEntity>()
    .ForMember("NetTotall", // Typo in a string
        o => o.MapFrom(s => s.Price));

// The C# compiler cannot compare this string with OrderEntity members.
// Validate the AutoMapper configuration to catch invalid member names.
```

### Chd.Mapping: a compile error

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
}

public partial class OrderEntity
{
    [MapProperty("Pricee * 100")] // The source has Price, not Pricee
    public decimal NetTotal { get; set; }
}

// The generator cannot find Pricee on the source type.
// The build fails.
```

## When to choose Chd.Mapping

Chd.Mapping is a direct fit when DTO and entity types are known at compile time and you want a short call site, generated and inspectable C# assignments, and mapping errors reported during the build. It also avoids profile setup and lookup at runtime.

AutoMapper can be a better fit when source or destination types must be selected dynamically, or an existing application already relies on its profiles and ecosystem.

## Moving from AutoMapper to Chd.Mapping

### Step 1: Install Chd.Mapping

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

### Step 2: Mark the DTO

For same-named properties, you do not need to configure every member separately:

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}

public class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}
```

### Step 3: Change the call

Before:

```csharp
var entity = _mapper.Map<OrderEntity>(dto);
```

After:

```csharp
OrderEntity entity = dto;
```

### Step 4: Remove unused setup

After replacing the call sites, remove the AutoMapper profile and DI registration only if nothing else in the application uses them. Keep unrelated mappings in place.

The call is now a direct assignment, a calculated rule sits beside its destination property, and generator-detectable errors are reported during the build.

## What Chd.Mapping changes in day-to-day code

- **One assignment instead of a mapper call:** use `OrderEntity entity = dto`; the reverse conversion can be written just as directly.
- **Less mapping setup:** no `IMapper` registration, profile class, or runtime profile lookup for generated mappings.
- **Keep a rule beside its destination property:** calculated expressions are written where the value is received instead of being maintained in a separate profile.
- **Catch supported mistakes during the build:** when the generator identifies an invalid member or expression, the build fails before a runtime path reaches the mapping.
- **Inspect the generated code:** open it with F12 or step through it in the debugger.
- **Shorter mapping time in this sample:** see the benchmark results above; the gain in a complete application depends on the workload.

## One million mappings, in familiar units

Applying the measured single-call averages linearly to one million mappings gives about **12 ms** for Chd.Mapping and **56 ms** for AutoMapper. That is about **4.7x less mapping time** in this sample. These values are an extrapolation, not a separately measured million-call run or an end-to-end API result.

## When AutoMapper may be a better fit

If mapping types must be selected dynamically or an application already depends on AutoMapper profiles, its flexibility may matter more than a shorter call site. For known DTO/entity pairs, Chd.Mapping offers a direct assignment, compile-time checks, and generated code you can inspect.

## Resources

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [Benchmark source in CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

## Summary

The benchmark project is `Chd.Mapping.Bechmark` in CHD Tutorials. It uses AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1, and BenchmarkDotNet 0.15.8. The results above come from Windows 11, .NET 8.0.34, and AMD Ryzen AI 9 HX 370. Use the command above to reproduce the run on your own machine.

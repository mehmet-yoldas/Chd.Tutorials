# Chd.Mapping vs AutoMapper: compile-time safety and reproducible benchmarks

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

This page compares the generated mapping in Chd.Mapping with AutoMapper using the benchmark project included in CHD Tutorials. The code checks and timing results are tied to that sample; the measured ratio changes with the environment.

## While you write the expression: compile time or runtime

You write the net total like this:

```csharp
[MapProperty("Price * (Tax + 100) / 100 - Discount")]
public decimal NetTotal { get; set; }
```

That argument is a string. Chd.Mapping reads it at compile time, as you write it. `Price`, `Tax`, and `Discount` must be properties of the other type. Type `Pricee` and the project does not build. The editor marks that word and says the name does not exist on the other type. You cannot start the application.

Leave a parenthesis unclosed, or write something that is not C#, and the result is the same. The build stops. You do not have to run the program to see it.

In AutoMapper the same formula as a lambda is checked: the compiler sees `s.Pricee`. If the formula is a string, or the destination member name is a string, the project still compiles:

```csharp
.ForMember("NetTotall", o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
```

The failure happens when `Map` reaches that member. In a test, or in production.

| While writing the expression | AutoMapper | Chd.Mapping |
|---|---|---|
| A wrong name such as `Pricee` | Lambda expressions are compiler-checked; string-based names need configuration validation | The build stops and the word is marked |
| A broken expression | A string is not compiler-checked; validate the configuration | The build stops |
| Where you see it | In typed expressions at compile time, or in string configuration validation | On the attribute, while compiling |

This comparison uses the mapping types and benchmark code in the CHD Tutorials repository's `Chd.Mapping.Bechmark` project. Performance figures below are outputs from that BenchmarkDotNet project, not estimates or measurements of a complete production API. They describe this sample and machine; run the commands below to measure your own environment.

## What the benchmark measures

The benchmark maps the same `OrderDto` to `OrderEntity` with the same calculated fields. AutoMapper's profile is built in global setup before timing; the timed method measures a warmed mapping call. The results do not include application startup, database access, network calls, or end-to-end request latency.

## Two mapping models

AutoMapper uses a mapping configuration and resolves mappings at runtime through `IMapper.Map`. Configuration and mapping plans are prepared and reused; this comparison does not claim AutoMapper rebuilds expression trees or uses reflection on every call.

Chd.Mapping generates ordinary C# conversion code at compile time. The call site is a typed assignment, and errors the generator can identify surface during the build. The benchmark compares warmed mapping calls for these approaches; it does not establish how either behaves in every application scenario.

### A separate mapping profile

```csharp
// The thing called "configuration"
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText, o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"))
    .ForMember(d => d.FullName, o => o.MapFrom(s => s.Name + " " + s.Surname));

// You now maintain THREE places:
// 1. OrderDto
// 2. OrderEntity
// 3. This mapping config
```

String-based member names are not checked against the destination type by the C# compiler; configuration validation can catch an invalid name.

### 4. A test that only checks setup

```csharp
// You need a test just to prove the mapping works
[Fact]
public void AutoMapper_Configuration_Should_Be_Valid()
{
    _mapper.ConfigurationProvider.AssertConfigurationIsValid();
}

// Why are we writing a test for the library's job?
```

## Chd.Mapping

Chd.Mapping generates the mapping while the project compiles. The conversion is typed C# code in the application; it does not look up a mapping profile or match properties through reflection at runtime.

### How it works

```csharp
// 1. Mark the DTO
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    // Chd.Mapping handles the expression
    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public string Name { get; set; }
    public string Surname { get; set; }

    [MapProperty("Name + ' ' + Surname")]
    public string FullName { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; }
}

// 2. Use it
OrderEntity entity = dto; // Implicit operator
```

### Generated code

Chd.Mapping writes plain C# at compile time:

```csharp
// Generated code (F12 lands here)
public static implicit operator OrderEntity(OrderDto dto)
{
    return new OrderEntity
    {
        Price = dto.Price,
        Tax = dto.Tax,
        Discount = dto.Discount,
        NetTotal = dto.Price * (dto.Tax + 100) / 100 - dto.Discount,
        Name = dto.Name,
        Surname = dto.Surname,
        FullName = dto.Name + " " + dto.Surname,
        IsActive = dto.IsActive,
        StatusText = dto.IsActive ? "Active" : "Passive"
    };
}
```

Four consequences:

- You see the real code
- F11 steps into it
- Code review can read the assignment
- IntelliSense knows the members

## Reproduce the benchmark

The benchmark project is part of [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). It targets .NET 8 and pins the BenchmarkDotNet, AutoMapper, and Chd.Mapping package versions in `Chd.Mapping.Bechmark.csproj`.

Install Git and the .NET 8 SDK, then run these commands in PowerShell:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

The first run restores NuGet packages automatically. BenchmarkDotNet builds and runs both the single-object and 20-item collection benchmarks. Results are printed in the console and written under `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`. Re-run on the target machine; timings vary with CPU, runtime, power mode, and background load.

## Performance numbers

These are one recorded run of the repository benchmark, included as a reference rather than a universal promise.

### Single object

```
| Method      |    Mean | Ratio | Allocated |
|------------ |--------:|------:|----------:|
| Chd.Mapping | 14.02 ns | 1.00x | 112 B |
| AutoMapper  | 75.70 ns | 5.69x | 112 B |
```

In this run, the single-object mapping call averaged 14.02 ns for Chd.Mapping and 75.70 ns for AutoMapper. Both allocate 112 B, primarily for the destination object. This result does not show zero allocations.

### Collection (20 objects)

```
| Method      |      Mean | Ratio | Allocated |
|------------ |----------:|------:|----------:|
| Chd.Mapping | 261.9 ns | 1.00x | 2.4 KB |
| AutoMapper  | 1,527.8 ns | 5.85x | 2.4 KB |
```

Collection results are generated by the same command above. They depend on the machine and runtime; use the output from your own run rather than treating a result from another environment as a fixed ratio.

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
    [MapProperty("Pricee * 100")] // TYPO!
    public decimal NetTotal { get; set; }
}

// The compiler says the name 'Pricee' does not exist
// The project does not build. You cannot run it.
```

## Mapping cases to validate in your own project

These are examples of cases worth testing when changing mapping approaches. They are not production incidents reported by this repository or measured by its benchmark.

### Example 1: Nullable source and non-nullable destination

When `int?` is mapped to `int`, decide explicitly what a null source should mean for your application (for example, reject it or use the destination type's default). Test that behavior before changing mapping libraries.

### Example 2: A runtime-only mapping rule

If your application selects source or destination types dynamically, a compile-time DTO/entity mapping may not fit. Confirm that requirement before choosing a source-generated mapper; this is a flexibility trade-off, not a measured AutoMapper performance defect.



## Allocation in this benchmark

Both methods create a destination `OrderEntity`, so allocation of the result object is expected. In the recorded single-object run, BenchmarkDotNet reports 112 B for each method. Generated mapping code does not mean creating the mapped object allocates no memory.

## When to use which

Chd.Mapping fits when:

- Compile-time checks for generated mappings are useful
- The map is between a known DTO and entity
- You want to inspect and debug the generated C# mapping code
- Avoiding runtime mapping configuration lookup fits the design

Typical fit: known request/response and domain model pairs, when compile-time checks and inspectable generated code are useful. Measure the application's own workload before making performance claims.

AutoMapper fits when:

- Mapping types or rules must be selected dynamically at runtime
- A large AutoMapper codebase is already in place
- Its configuration model or ecosystem fits the application

Typical fit: existing applications that depend on those runtime capabilities.

## Moving from AutoMapper to Chd.Mapping

### Step 1: Install Chd.Mapping

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

### Step 2: Convert the DTO

Before (AutoMapper):

```csharp
public class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}

// In the profile:
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, 
        o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100));
```

After (Chd.Mapping):

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }

    [MapProperty("Price * (Tax + 100) / 100")]
    public decimal NetTotal { get; set; }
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

### Step 4: Remove the profile

```bash
rm -rf Mappings/
# Remove AutoMapper from DI
# services.AddAutoMapper(typeof(Program));
```

When that is done the map is faster, a mistake shows up at compile time, and the formula no longer lives in a third file.

## What these measurements do not show

This repository benchmark measures mapping methods only. It does not measure application P95 latency, total process memory, GC pause time in a running service, or production defect rates. Those outcomes depend on the full application and must be measured in its own workload.

## What the library gives you

Once Chd.Mapping is referenced, the mapping is part of your project's build. What you use is this:

- There is no `IMapper` registration and no profile class. The call is the assignment `OrderEntity entity = dto`.
- The formula sits on the property that receives the value. You do not keep a DTO, an entity, and a third configuration file in step.
- A wrong property name fails the build. The mistake does not wait until the application maps that member.
- The generated method is plain C#. F12 opens it, F11 steps into it, and reviewers can read it.
- In the recorded run, the warmed single-object call is shorter with Chd.Mapping. Both implementations allocate 112 B for the mapped result in this sample; this benchmark does not establish zero allocations.

## Three common objections

### "AutoMapper is fast enough"

It may be. The benchmark is a focused mapping-method comparison, not evidence that switching libraries will improve an application's end-to-end response time or operating cost. Measure the actual hot path and workload before deciding.

### "Chd.Mapping is complicated"

The AutoMapper profile is the longer of the two:

```csharp
// AutoMapper: 15 lines
public class OrderProfile : Profile
{
    public OrderProfile()
    {
        CreateMap<OrderDto, OrderEntity>()
            .ForMember(...)
            .ForMember(...)
            .ForMember(...);
    }
}

// Chd.Mapping: 3 lines
[MapTo(typeof(OrderEntity))]
public partial class OrderDto { }
```

### "I need AutoMapper's features"

Most codebases use a small part of the AutoMapper surface. The common pattern is a DTO mapped to an entity. Chd.Mapping emits that pattern directly.

## Resources

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [Benchmark source in CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

## Summary

The code-level comparison and the measurements on this page come from the `Chd.Mapping.Bechmark` project in CHD Tutorials. The project currently references AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1, and BenchmarkDotNet 0.15.8. These results are one local run on Windows 11 with .NET SDK 11.0.100, .NET 8.0.34 runtime, and an AMD Ryzen AI 9 HX 370; they are a reproducible sample, not a guarantee for other hardware or application workloads.

- Single object: 14.02 ns for Chd.Mapping and 75.70 ns for AutoMapper; both allocated 112 B
- 20-object collection: 261.9 ns and 1,527.8 ns respectively; both allocated 2.4 KB
- Compile-time checks for generated mappings
- A direct, inspectable C# assignment at the call site
- The included project lets you reproduce the measurements on your own machine

The move is the four steps above.

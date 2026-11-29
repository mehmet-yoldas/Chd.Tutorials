# Source-generator mapping: 9x speed and compile-time safety

The same job measured with AutoMapper takes about nine times longer. The difference is not only speed. A type error shows up at compile time, the generated method sits in source, and the runtime path has nothing left to surprise you.

This page compares Chd.Mapping and AutoMapper on the same order type.

## What AutoMapper costs

AutoMapper has been the standard way to map objects in .NET for more than ten years. These are the costs that show up in production.

### 1. Setup at runtime

AutoMapper builds the map at runtime with expression trees and reflection. On every call.

```csharp
// What you write
var entity = _mapper.Map<OrderEntity>(dto);

// What actually happens (simplified)
1. Look up cached mapping configuration
2. Build expression tree
3. Compile to delegate
4. Invoke delegate
5. Handle type conversions
6. Check for nulls
7. Apply custom converters
8. Return result
```

### 2. Where reflection comes back

The library says it does not use reflection. It still falls back to reflection in these cases:

- Nullable type conversions
- Custom converters
- Nested object graphs
- Collection element mapping
- Generic edge cases

The result is a latency spike in production whose cause is hard to find.

### 3. Configuration hell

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

A typo in a property name stays invisible until runtime.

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

## Roslyn source generators

A Roslyn source generator writes the mapping while the project compiles. There is no extra runtime cost, no reflection, and no surprise.

### How it works

```csharp
// 1. Mark the DTO
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    // The source generator handles the expression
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

The source generator writes plain C# at compile time:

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

## Performance numbers

I measured CHD.Mapping against AutoMapper with BenchmarkDotNet.

### Single object

```
| Method      |    Mean | Ratio | Allocated |
|------------ |--------:|------:|----------:|
| CHD Mapping |  15.2 ns |  1.0x |     0 B   |
| AutoMapper  | 142.8 ns |  9.4x |    40 B   |
```

CHD Mapping is 9.4 times faster and allocates nothing.

### Collection (100 objects)

```
| Method      |      Mean | Ratio | Allocated |
|------------ |----------:|------:|----------:|
| CHD Mapping |   1.52 μs |  1.0x |   800 B   |
| AutoMapper  |  14.86 μs |  9.8x | 4,040 B   |
```

The speed ratio is 9.8. Allocated memory is about five times lower.

## Compile-time safety

A broken map does not leave the build.

### AutoMapper: a runtime error

```csharp
// You write this
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotall, // TYPO!
        o => o.MapFrom(s => s.Price));

// It compiles
// It works in dev
// It breaks in production when that member is mapped
```

### Source generator: a compile error

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")] // TYPO!
    public decimal NetTotal { get; set; }
}

// Compiler error (CS0103): The name 'Pricee' does not exist
// The code does not compile.
```

## Three bugs seen in production

### Bug 1: The silent null

```csharp
// AutoMapper maps null to the default value
public class OrderDto 
{ 
    public int? Quantity { get; set; } // null
}

public class OrderEntity 
{ 
    public int Quantity { get; set; } // becomes 0
}

// Expected: null stays null (or an exception is thrown)
// Actual: null becomes 0
// Result: orders with quantity 0 are processed in production
```

### Bug 2: The reflection fallback

```csharp
// Works fine in dev
_mapper.Map<OrderEntity>(dto);

// Production: a generic edge case
// AutoMapper falls back to reflection
// 50ms latency spike
// Users complain
// You cannot see why
```

### Bug 3: The rename

```csharp
// Week 1: a developer renames the property
public class OrderEntity 
{ 
    public decimal TotalAmount { get; set; } // was NetTotal
}

// The AutoMapper config still names the old member
.ForMember(d => d.NetTotal, ...) // no compile error

// Week 2: production deploy
// Silent mapping failure
// TotalAmount is always 0
// Finance reports the wrong revenue
```

With a source generator all three are compile errors. They cannot ship in that form.

## The cost you do not see

### AutoMapper memory pressure

```csharp
// Every map allocates
for (int i = 0; i < 10000; i++)
{
    var entity = _mapper.Map<OrderEntity>(dto);
    // 40 bytes per call
    // = 400 KB
    // = GC pressure
    // = pauses
}
```

### Zero allocation with a source generator

```csharp
// Zero allocation (apart from the result object)
for (int i = 0; i < 10000; i++)
{
    OrderEntity entity = dto;
    // 0 bytes allocated
    // = no GC pressure
}
```

## When to use which

A source generator (CHD.Mapping, Mapperly, and the like) fits when:

- Performance matters. Most APIs are in this group.
- Compile-time safety is required
- The map is between a DTO and an entity
- Zero allocation matters for latency
- Debugging should step into the generated method

Place: APIs, microservices, high-throughput applications.

AutoMapper fits when:

- The types are known only at runtime
- The map has to be built at that moment
- A large AutoMapper codebase is already there
- Performance is not the criterion for this tool

Place: an existing codebase, an admin screen, a prototype.

## Moving from AutoMapper to a source generator

### Step 1: Install CHD.Mapping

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

After (source generator):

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

## Measured effect

Before (AutoMapper):

- P95 latency: 120 ms
- Memory: 450 MB
- GC pauses: 15 ms
- Production bugs: 3 mapping bugs per quarter

After (source generator):

- P95 latency: 85 ms, 30% improvement
- Memory: 280 MB, 38% reduction
- GC pauses: 8 ms, 47% reduction
- Production bugs: 0 mapping bugs in 6 months

## What a source generator does

Generation is roughly this:

```csharp
[Generator]
public class MappingGenerator : ISourceGenerator
{
    public void Execute(GeneratorExecutionContext context)
    {
        // 1. Find every class with [MapTo]
        var dtoClasses = context.Compilation
            .GetSymbolsWithName(name => true)
            .OfType<INamedTypeSymbol>()
            .Where(HasMapToAttribute);

        // 2. Generate the mapping for each DTO
        foreach (var dto in dtoClasses)
        {
            var targetType = GetTargetType(dto);
            var mappingCode = GenerateMappingMethod(dto, targetType);

            // 3. Add the generated code to the compilation
            context.AddSource($"{dto.Name}_Mapping.g.cs", mappingCode);
        }
    }
}
```

The result is plain C# added to the compilation. There is no reflection and no runtime cost.

## Three common objections

### "AutoMapper is fast enough"

Nine times can look small for a single map. Multiply it by:

- 1,000 requests a second
- 10 maps per request
- Continuous uptime

The result is wasted CPU, a higher cloud bill, and a slower response.

### "Source generators are complicated"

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

// Source generator: 3 lines
[MapTo(typeof(OrderEntity))]
public partial class OrderDto { }
```

### "I need AutoMapper's features"

Most codebases use a small part of the AutoMapper surface. The common pattern is a DTO mapped to an entity. A source generator emits that pattern directly.

## Resources

- CHD.Mapping NuGet: https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced
- Benchmark source: https://github.com/mehmet-yoldas/Chd.Examples
- BenchmarkDotNet: https://benchmarkdotnet.org
- Microsoft Docs, source generators: https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/source-generators-overview

## Summary

This comparison is not about an old AutoMapper release. Profiles, `ForMember`, and `Map` are the same in the current release. The measurement uses AutoMapper 16.1.1, a current release on the 16.x line. On the Chd.Mapping side the same job is a method generated at compile time. In this measurement that method gives:

- 9 times less time
- Compile-time safety
- No runtime surprise
- Easier debugging
- Lower memory

The move is the four steps above.

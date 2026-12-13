# CHD Mapping vs AutoMapper – Performance Benchmark

> **[🇹🇷 Türkçe karşılaştırma](../../Docs/Chd.Mapping.Comparison.tr.md)**

This project benchmarks **CHD Mapping** (source-generated at compile time) and **AutoMapper** (configured at runtime) using the same sample types and same-named property assignments. The timings show the mapping-call difference; the generated code and setup illustrate what changes in day-to-day development.

---

## 🎯 What We're Comparing

### CHD Mapping (Source Generator Approach)

CHD Mapping uses .NET source generators to create mapping code at compile time.

**How it works:**
- Mark the source DTO with `[MapTo]`
- Mapping code is generated during compilation
- Same-named properties are copied; calculated values can be declared on their destination properties
- No runtime mapping profile lookup or property matching through reflection

**Example:**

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

// Usage - simple implicit conversion
OrderEntity entity = dto;
```

### AutoMapper (Runtime Mapping)

AutoMapper is the most popular runtime mapping library for .NET.

**How it works:**
- Configure mappings at application startup
- Uses expression trees compiled to delegates
- Mapping happens at runtime
- Uses its configured mapping plan at runtime; behavior depends on the mapping configuration

**Example:**

```csharp
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal,
        o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText,
        o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));

// Usage
var entity = _mapper.Map<OrderEntity>(dto);
```

---

## ⚖️ What the benchmark measures

Both implementations copy the same-named properties from `OrderDto` to `OrderEntity`. Values such as `NetTotal` and `StatusText` are set up before the timed call; calculated-property rules are not part of this benchmark. AutoMapper's profile is also created before timing. BenchmarkDotNet measures warmed mapping calls, not startup, application requests, database access, or network activity.

---

## 📊 Benchmark Results

### Single Object Mapping

```
BenchmarkDotNet 0.15.8, Windows 11
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100; benchmark host .NET 8.0.34

| Method      | Mean     | Allocated |
|------------ |---------:|----------:|
| CHD Mapping | 11.92 ns | 112 B |
| AutoMapper  | 55.54 ns | 112 B |
```

In this run, CHD Mapping's single-object call took about 4.7x less time. Applying the measured averages to one million mappings gives about 12 ms for CHD Mapping and 56 ms for AutoMapper. This is an extrapolation from per-call averages, not a separate million-call test.

### Collection Mapping (20 objects)

```
| Method      | Mean        | Allocated |
|------------ |------------:|----------:|
| CHD Mapping | 265.2 ns    | 2.4 KB |
| AutoMapper  | 1,190.2 ns  | 2.4 KB |
```

The collection benchmark maps 20 objects in one call. In this run CHD Mapping took about 4.5x less time. These measurements depend on the machine and runtime.

---

## 🛡️ What the generated mapping looks like

This example illustrates the generated code; the benchmark above measures same-named property copies, not these calculations.

**CHD Mapping generates code like this:**
```csharp
// Generated at compile time
public static implicit operator OrderEntity(OrderDto dto)
{
    return new OrderEntity
    {
        Price = dto.Price,
        Tax = dto.Tax,
        NetTotal = dto.Price * (dto.Tax + 100) / 100 - dto.Discount,
        StatusText = dto.IsActive ? "Active" : "Passive"
    };
}
```

AutoMapper applies its configured mapping plan at runtime. Its profile is prepared before the timed call. Chd.Mapping's conversion is generated as ordinary C# during compilation.

---

## 🚀 Running the Benchmarks

### Prerequisites

- .NET 8 SDK
- Dependencies are restored from the project file when you run the benchmark.

### Run

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Benchmarks\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

### Output

```
// * Summary *

BenchmarkDotNet 0.15.8, OS=Windows 11
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100; benchmark host .NET 8.0.34

| Method                    |      Mean | Ratio | Allocated |
|-------------------------- |----------:|------:|----------:|
| ChdCollectionMap          | 265.2 ns   | 1.00x | 2.4 KB |
| AutoMapperCollectionMap   | 1,190.2 ns | 4.49x | 2.4 KB |
```

---

## 🎯 When to Use Each Approach

### Use CHD Mapping (or similar source generators) When:

- ✅ **You want compile-time checks** for generated mappings
- ✅ **Mappings are between known types** (DTO ↔ Entity)
- ✅ **You prefer explicit code** that is easy to inspect and debug
- ✅ **Avoiding runtime mapping profile lookup** fits the design

### Use AutoMapper When:

- ✅ **Mapping types or rules must be selected dynamically at runtime**
- ✅ **You're already invested** in an existing codebase
- ✅ **Its configuration model or ecosystem** fits your application's requirements

Measure your own application workload before making performance decisions.

---

## 📁 Project Structure

```
Chd.Mapping.Bechmark/
├── CollectionBenchmark.cs   # Main benchmark class
├── OrderDto.cs              # Source DTO with attributes
├── OrderEntity.cs           # Target entity
└── Program.cs               # BenchmarkRunner entry point
```

---

## 🔬 Benchmark Configuration

```csharp
[MemoryDiagnoser]
[Orderer(BenchmarkDotNet.Order.SummaryOrderPolicy.FastestToSlowest)]
public class CollectionBenchmark
{
    private List<OrderDto> _dtos;
    private IMapper _mapper;
    private const int Count = 20;

    [GlobalSetup]
    public void Setup()
    {
        // Pre-warm AutoMapper (fair comparison)
        var config = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<OrderDto, OrderEntity>();
        });
        _mapper = config.CreateMapper();

        // Create test data
        _dtos = new List<OrderDto>(Count);
        for (int i = 0; i < Count; i++)
        {
            _dtos.Add(new OrderDto
            {
                Price = 100,
                Tax = 18,
                Discount = 2,
                NetTotal = 116,
                StatusText = "Active",
                IsActive = true,
                Name = "Mehmet",
                Surname = "Yoldas"
            });
        }
    }

    [Benchmark(Baseline = true)]
    public List<OrderEntity> ChdCollectionMap()
    {
        var result = new List<OrderEntity>(Count);
        for (int i = 0; i < Count; i++)
            result.Add((OrderEntity)_dtos[i]);
        return result;
    }

    [Benchmark]
    public List<OrderEntity> AutoMapperCollectionMap()
    {
        var result = new List<OrderEntity>(Count);
        for (int i = 0; i < Count; i++)
            result.Add(_mapper.Map<OrderEntity>(_dtos[i]));
        return result;
    }
}
```

---

## 💡 Key Takeaways

1. **Less code at the call site:** `OrderEntity entity = dto` replaces `_mapper.Map<OrderEntity>(dto)`.
2. **Find supported mapping mistakes during the build:** they do not wait for a runtime path.
3. **No separate profile setup for generated mappings:** the conversion is ordinary C# generated into the project.
4. **Faster in this run:** about 4.7x for one object and 4.5x for a collection of 20. Repeat the benchmark on your own machine before applying the figures to an application.

---

## 📚 Learn More

- **CHD Mapping NuGet**: https://www.nuget.org/packages/Chd.Mapping.Roslyn
- **AutoMapper**: https://docs.automapper.org/
- **BenchmarkDotNet**: https://benchmarkdotnet.org
- **Source Generators Overview**: https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/source-generators-overview

---

## 🤝 Contributing

Found an issue with the benchmarks? Have suggestions for additional scenarios? PRs welcome!

---

## 📝 License

MIT License - see [LICENSE](../LICENSE) for details

---

<p align="center">
  <strong>⭐ If you found this useful, give it a star! ⭐</strong>
</p>

<p align="center">
  <sub>Built with .NET 8 and BenchmarkDotNet</sub>
</p>

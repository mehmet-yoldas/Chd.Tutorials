# CHD Mapping vs AutoMapper – Performance Benchmark

> **[🇹🇷 Türkçe karşılaştırma](../Docs/Chd.Mapping.Comparison.tr.md)**

This project compares **CHD Mapping** (source-generated, compile-time) and **AutoMapper** (runtime-configured) object mapping for the sample types and mapping rules included here.

The goal isn't to declare a winner, but to provide **concrete performance data** so you can make informed decisions for your specific use case.

---

## 🎯 What We're Comparing

### CHD Mapping (Source Generator Approach)

CHD Mapping uses .NET source generators to create mapping code at compile time.

**How it works:**
- Decorate DTOs with attributes
- Mapping code is generated during compilation
- No runtime mapping profile lookup or property matching through reflection

**Example:**

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    // Source generator handles complex expressions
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

## ⚖️ Fair Comparison Methodology

To ensure a fair benchmark:

* ✅ **AutoMapper configuration is pre-warmed** - not included in measurements
* ✅ **Identical mapping logic** on both sides
* ✅ **Same business rules** (calculations, conditionals)
* ✅ **Multiple iterations** to eliminate JIT noise
* ❌ **Configuration overhead excluded** - we only measure mapping time
* ❌ **Cold start excluded** - both approaches are warmed up

We're measuring **pure mapping performance**, nothing else.

---

## 📊 Benchmark Results

### Single Object Mapping

```
BenchmarkDotNet 0.15.8, Windows 11
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100; benchmark host .NET 8.0.34

| Method      |    Mean | Ratio | Allocated |
|------------ |--------:|------:|----------:|
| CHD Mapping | 14.02 ns | 1.00x | 112 B |
| AutoMapper  | 75.70 ns | 5.69x | 112 B |
```

**Key Findings:**
- In this recorded run, the single-object mapping call averaged 14.02 ns for CHD Mapping and 75.70 ns for AutoMapper.
- Both methods allocated 112 B, primarily for the destination object.
- These numbers are one machine's result, not a universal ratio or a measurement of a complete application.

### Collection Mapping (20 objects)

```
| Method      |      Mean | Ratio | Allocated |
|------------ |----------:|------:|----------:|
| CHD Mapping | 261.9 ns | 1.00x | 2.4 KB |
| AutoMapper  | 1,527.8 ns | 5.85x | 2.4 KB |
```

The collection benchmark maps 20 objects. In this run, both implementations allocated 2.4 KB; the timing and allocation values depend on the machine and runtime.

---

## 🛡️ How the Mapping Approaches Differ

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

AutoMapper uses its configured mapping plan at runtime. The configuration is prepared before the timed benchmark call; this benchmark does not claim AutoMapper rebuilds the plan on each call or falls back to reflection in the listed scenarios. Chd.Mapping's conversion code is generated during compilation.

---

## 🚀 Running the Benchmarks

### Prerequisites

- .NET 8 SDK
- Dependencies are restored from the project file when you run the benchmark.

### Run

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

### Output

```
// * Summary *

BenchmarkDotNet 0.15.8, OS=Windows 11
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100; benchmark host .NET 8.0.34

| Method                    |      Mean | Ratio | Allocated |
|-------------------------- |----------:|------:|----------:|
| ChdCollectionMap          | 261.9 ns   | 1.00x | 2.4 KB |
| AutoMapperCollectionMap   | 1,527.8 ns | 5.85x | 2.4 KB |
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
            cfg.CreateMap<OrderDto, OrderEntity>()
                .ForMember(d => d.NetTotal,
                    o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
                .ForMember(d => d.StatusText,
                    o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));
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

1. **The recorded single-object run** measured 14.02 ns for CHD Mapping and 75.70 ns for AutoMapper; both allocated 112 B.
2. **The 20-object collection run** measured 261.9 ns and 1,527.8 ns respectively; both allocated 2.4 KB.
3. **Compile-time checks** catch generator-detectable mapping errors during the build.
4. **Generated C# code** can be inspected and debugged.
5. **Results depend on the machine and runtime**; benchmark your own workload before drawing application-level conclusions.

---

## 📚 Learn More

- **CHD Mapping NuGet**: https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced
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

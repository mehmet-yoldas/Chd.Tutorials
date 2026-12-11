# Chd.Mapping

[Türkçe](./Chd.Mapping.tr.md)

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) generates the copy between two types at compile time. There is no `IMapper` registration, no profile class, and no reflection at runtime. The class you write is `partial`. The generator fills in the missing part.

This page installs the library and maps one order from end to end. The speed and memory comparison with AutoMapper is a separate page: [Comparison](./Chd.Mapping.Comparison.md).

## Contents

- [Clone the repository and run the load test](#clone-the-repository-and-run-the-load-test)
- [Installation](#installation)
- [Why Chd.Mapping?](#why-chdmapping)
- [Define the DTO and entity](#define-the-dto-and-entity)
- [Properties with the same name](#properties-with-the-same-name)
- [Calculated properties](#calculated-properties)
- [Inspect the generated code](#inspect-the-generated-code)
- [Mapping lists](#mapping-lists)
- [What happens when a name is wrong?](#what-happens-when-a-name-is-wrong)
- [Sample project and benchmarks](#sample-project-and-benchmarks)

## Clone the repository and run the load test

These optional steps let you run the sample repository and see Chd.Mapping and AutoMapper map 1,000 DTOs in Grafana. You do not need to run the load test to use the library.

1. Clone the repository, then open `Chd.Tutorials.slnx` in Visual Studio:

   ```powershell
   git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
   Set-Location .\Chd.Tutorials
   ```

2. Start Docker Desktop. The metrics and Grafana dashboard use the monitoring services; if the stack is not running, `Chd.LoadTests` attempts to start it.
3. In Visual Studio, right-click the `Chd.LoadTests` project and select **Set as Startup Project**.
4. Select the **Release** configuration in the toolbar and press F5.
5. Choose **6** from the console menu. The test runs for 20 seconds at each concurrency level: 1, 2, and 4 copies.
6. Follow the results in the [Grafana Mapping dashboard](http://localhost:3000/d/chd-mapping) (`admin` / `admin`). NBomber writes reports to the `reports` folder in the repository root.

See the [Comparison](./Chd.Mapping.Comparison.md) page for what the measurements mean and their limitations.

## Installation

Add the package to your project. You do not need a separate Fody or analyzer package; the source generator and IDE support are included in the NuGet package.

```bash
dotnet add package Chd.Mapping.Roslyn
```

The attributes live in `Chd.Mapping.Abstractions`.

```csharp
using Chd.Mapping.Abstractions;
```

There is no service registration in `Program.cs` and no `AddAutoMapper`-style line to add.

## Why Chd.Mapping?

When both types and mapping rules are known at compile time, Chd.Mapping keeps the everyday mapping path direct:

- Same-named properties need no rules; `[MapTo]` is enough.
- The conversion is an assignment: `OrderEntity entity = dto;`. No separate `Map()` call or `IMapper` dependency is needed.
- While editing a `[MapProperty]` expression, press `Ctrl+Space` for IntelliSense suggestions from the counterpart type. You do not need to memorize or manually complete every property name.
- If you enter an invalid property name, the IDE marks it in the expression before the build; the generator also reports supported mapping errors during compilation.
- Generated assignments are ordinary C#; open them with F12 and step through them while debugging.

The benefit is not just a shorter mapping call: this conversion needs no profile registration or runtime mapper lookup, and supported expression mistakes are visible while editing and at build time. The sections below show the expression syntax and an example diagnostic.

## Define the DTO and entity

The source is the type that carries `[MapTo]`. The target is the type passed to that attribute. The source must be `partial`. The generator writes the conversion into that part. Without `partial`, the project does not build. The message says the class must be `partial`.

A member that exists only on the source is not copied. A member that exists only on the target is left unset.

The sample in this repository is `Benchmarks/Chd.Mapping.Bechmark/OrderDto.cs`. The same shape in your own project looks like this.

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

    public string Name { get; set; } = "";
    public string Surname { get; set; } = "";

    [MapProperty("Name + ' ' + Surname")]
    public string FullName { get; set; } = "";

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; } = "";
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal NetTotal { get; set; }
    public string Name { get; set; } = "";
    public string Surname { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; }
    public string StatusText { get; set; } = "";
}
```

`OrderEntity` may also be `partial`. The class that must be `partial` is the one that carries `[MapTo]`.

## Properties with the same name

A property without `[MapProperty]` is copied by name. Letter case does not break the match.

One object comes back through an implicit operator. You do not write a method call.

```csharp
var dto = new OrderDto
{
    Price = 100,
    Tax = 18,
    Discount = 2,
    Name = "Mehmet",
    Surname = "Yoldas",
    IsActive = true
};

OrderEntity entity = dto;
OrderDto back = entity;
```

When `dto` is null, the generated operator returns null. You do not add another null check.

`Price`, `Tax`, `Discount`, `Name`, `Surname`, and `IsActive` travel unchanged in both directions.

## Calculated properties

`[MapProperty]` is a C# expression. The expression sits on the property that receives the value. In this sample the three expressions sit on `OrderDto`. The generator uses them on the conversion whose destination is `OrderDto`, which is `OrderDto back = entity`.

The words in the expression are properties of the other type. Put the caret inside the quotes and press `Ctrl+Space` to get IntelliSense suggestions for public instance properties on that counterpart type; the editor helps complete the expression as you type. A single quote becomes a double quote in the generated code, so `Name + ' ' + Surname` becomes `" "`.

| Input | Expression | Result |
|---|---|---|
| Price 100, Tax 18, Discount 2 | `Price * (Tax + 100) / 100 - Discount` | 116 |
| Name Mehmet, Surname Yoldas | `Name + ' ' + Surname` | Mehmet Yoldas |
| IsActive true | `IsActive ? 'Active' : 'Passive'` | Active |

On `OrderEntity entity = dto` those three attributes are not on `OrderEntity`. In that direction the generator copies the same-named field. To have the calculation written into `entity.NetTotal`, put `[MapProperty]` on the property of `OrderEntity`. The expression still names properties of the other type, `OrderDto`.

## Inspect the generated code

After a build, a `Generated` node appears in the solution. Look for two files:

- `OrderDto_To_OrderEntity_MappingDtoToEntity.g.cs`
- `OrderEntity_To_OrderDto_MappingEntityToDto.g.cs`

In Visual Studio, F12 on `OrderEntity entity = dto` lands in the operator in the first file. The body is part of the classes you wrote. F11 steps through it.

The operator from entity to DTO is essentially this:

```csharp
public static implicit operator OrderDto(OrderEntity entity)
{
    if (entity == null) return null;
    return new OrderDto
    {
        Price = entity.Price,
        Tax = entity.Tax,
        Discount = entity.Discount,
        NetTotal = entity.Price * (entity.Tax + 100) / 100 - entity.Discount,
        Name = entity.Name,
        Surname = entity.Surname,
        FullName = entity.Name + " " + entity.Surname,
        IsActive = entity.IsActive,
        StatusText = entity.IsActive ? "Active" : "Passive"
    };
}
```

Open the file and read the assignment. If the expression is missing, the attribute is not on the destination property. The mapping is the assignment you see in that file.

## Mapping lists

`[MapTo]` also generates a `Map` extension. You build the list. Each item goes through the same implicit operator.

```csharp
List<OrderDto> orders = LoadOrders();
IEnumerable<OrderEntity> entities = orders.Map();
```

When `orders` is null, `Map` returns an empty sequence and does not throw. The return type is `IEnumerable`. Call `orders.Map().ToList()` when you need a list.

## What happens when a name is wrong?

IntelliSense suggestions are available while editing a `[MapProperty]` expression. The Roslyn analyzer also marks known errors in the editor, and the generator checks supported expressions and source property names during compilation.

For example, if the counterpart type has `Price` but the expression says `Pricee`:

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")]
    public decimal NetTotal { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
}
```

The analyzer reports that `Pricee` is not a property of `OrderEntity` and marks the typo in the attribute expression, rather than pointing into generated code. The build also reports supported expression errors.

| Error | When it appears |
|---|---|
| The class with `[MapTo]` is not `partial` | During compilation |
| An expression refers to a property missing from the counterpart type | In the editor and during compilation |
| An expression uses syntax the generator does not support | During compilation |

This validation does not prove that the business rule produces the intended result; test the calculation as well.

## Sample project and benchmarks

The sample types and BenchmarkDotNet benchmarks live in `Chd.Mapping.Bechmark`. `OrderDto` there uses the attributes on this page.

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

Run in the Release configuration; BenchmarkDotNet runs both the single-object `MappingBenchmark` and the 20-item `CollectionBenchmark`. Results appear in the console and under `Benchmarks\Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`.

The two measured paths are the CHD implicit conversion and the AutoMapper profile that computes the same values with `ForMember` at runtime.

What the numbers mean, and when to pick each path, is in [Comparison](./Chd.Mapping.Comparison.md).

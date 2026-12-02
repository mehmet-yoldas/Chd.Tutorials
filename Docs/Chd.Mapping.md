# Chd.Mapping

[Türkçe](./Chd.Mapping.tr.md)

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) generates the copy between two types at compile time. There is no `IMapper` registration, no profile class, and no reflection at runtime. The class you write is `partial`. The generator fills in the missing part.

This page installs the library and maps one order from end to end. The speed and memory comparison with AutoMapper is a separate page: [Comparison](./Chd.Mapping.Comparison.md).

## Contents

- [Installation](#installation)
- [Why Chd.Mapping?](#why-chdmapping)
- [Define the two types](#define-the-two-types)
- [Properties with the same name](#properties-with-the-same-name)
- [A calculated property](#a-calculated-property)
- [Open the generated code](#open-the-generated-code)
- [Lists](#lists)
- [Errors the compiler catches](#errors-the-compiler-catches)
- [Run the 1,000-item load test](#run-the-1000-item-load-test)
- [Run the sample](#run-the-sample)

## Installation

1. Start Docker Desktop. The load-test metrics and Grafana dashboard rely on the monitoring services in Docker; if the stack is not running, the project tries to start it.
2. In Visual Studio, right-click the `Chd.LoadTests` project and select **Set as Startup Project**.
3. Select the **Release** configuration in the toolbar and press F5.
4. Choose **6** from the console menu. The test runs for 20 seconds at each concurrency level: 1, 2, and 4 copies.
5. Follow the results in the [Grafana Mapping dashboard](http://localhost:3000/d/chd-mapping). NBomber writes reports under the `reports` folder.

```bash
dotnet add package Chd.Mapping.Roslyn
```

The attributes live in `Chd.Mapping.Abstractions`.

```csharp
using Chd.Mapping.Abstractions;
```

There is no service registration in `Program.cs`. There is no line that corresponds to `AddAutoMapper`.

## Why Chd.Mapping?

When both types and mapping rules are known at compile time, Chd.Mapping keeps the everyday mapping path direct:

- Same-named properties need no rules; `[MapTo]` is enough.
- The conversion is an assignment: `OrderEntity entity = dto;`. No separate `Map()` call or `IMapper` dependency is needed.
- While editing a `[MapProperty]` expression, press `Ctrl+Space` for IntelliSense suggestions from the counterpart type. You do not need to memorize or manually complete every property name.
- If you enter an invalid property name, the IDE marks it in the expression before the build; the generator also reports supported mapping errors during compilation.
- Generated assignments are ordinary C#; open them with F12 and step through them while debugging.

The benefit is not just a shorter mapping call: this conversion needs no profile registration or runtime mapper lookup, and supported expression mistakes are visible while editing and at build time. The sections below show the expression syntax and an example diagnostic.

## Define the two types

The source is the type that carries `[MapTo]`. The target is the type passed to that attribute. The source must be `partial`. The generator writes the conversion into that part. Without `partial`, the project does not build. The message says the class must be `partial`.

A member that exists only on the source is not copied. A member that exists only on the target is left unset.

The sample in this repository is `Chd.Mapping.Bechmark/OrderDto.cs`. The same shape in your own project looks like this.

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

## A calculated property

`[MapProperty]` is a C# expression. The expression sits on the property that receives the value. In this sample the three expressions sit on `OrderDto`. The generator uses them on the conversion whose destination is `OrderDto`, which is `OrderDto back = entity`.

The words in the expression are properties of the other type. Put the caret inside the quotes and press `Ctrl+Space` to get IntelliSense suggestions for public instance properties on that counterpart type; the editor helps complete the expression as you type. A single quote becomes a double quote in the generated code, so `Name + ' ' + Surname` becomes `" "`.

| Input | Expression | Result |
|---|---|---|
| Price 100, Tax 18, Discount 2 | `Price * (Tax + 100) / 100 - Discount` | 116 |
| Name Mehmet, Surname Yoldas | `Name + ' ' + Surname` | Mehmet Yoldas |
| IsActive true | `IsActive ? 'Active' : 'Passive'` | Active |

On `OrderEntity entity = dto` those three attributes are not on `OrderEntity`. In that direction the generator copies the same-named field. To have the calculation written into `entity.NetTotal`, put `[MapProperty]` on the property of `OrderEntity`. The expression still names properties of the other type, `OrderDto`.

## Open the generated code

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

## Lists

`[MapTo]` also generates a `Map` extension. You build the list. Each item goes through the same implicit operator.

```csharp
List<OrderDto> orders = LoadOrders();
IEnumerable<OrderEntity> entities = orders.Map();
```

When `orders` is null, `Map` returns an empty sequence and does not throw. The return type is `IEnumerable`. Call `orders.Map().ToList()` when you need a list.

## Errors the compiler catches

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

## Run the 1,000-item load test

`Chd.LoadTests` maps the same 1,000 DTOs to entities with Chd.Mapping and AutoMapper. This scenario is not required to use the library; use it to inspect the load-test run and Grafana dashboard.

1. Start Docker Desktop. The load-test metrics and Grafana dashboard rely on the monitoring services in Docker; if the stack is not running, the project tries to start it.
2. In Visual Studio, right-click the `Chd.LoadTests` project and select **Set as Startup Project**.
3. Select the **Release** configuration in the toolbar and press F5.
4. Choose **6** from the console menu. The test runs for 20 seconds at each concurrency level: 1, 2, and 4 copies.
5. Follow the results in the [Grafana Mapping dashboard](http://localhost:3000/d/chd-mapping). NBomber writes reports under the `reports` folder.

If the monitoring stack does not start, check that Docker Desktop is running. See the [Comparison](./Chd.Mapping.Comparison.md) page for measurement details and how to interpret the results.

## Run the sample

The ready types and the BenchmarkDotNet run live in `Chd.Mapping.Bechmark`. `OrderDto` there uses the attributes on this page.

```bash
cd Chd.Mapping.Bechmark
dotnet run -c Release
```

Run in the Release configuration; BenchmarkDotNet runs both the single-object `MappingBenchmark` and the 20-item `CollectionBenchmark`. Results appear in the console and under `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results`.

The two measured paths are the CHD implicit conversion and the AutoMapper profile that computes the same values with `ForMember` at runtime.

What the numbers mean, and when to pick each path, is in [Comparison](./Chd.Mapping.Comparison.md).

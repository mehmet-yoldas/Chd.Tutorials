# Chd.Mapping

[Türkçe](./Chd.Mapping.tr.md)

[Chd.Mapping.Roslyn.Advanced](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced) generates the copy between two types at compile time. There is no `IMapper` registration, no profile class, and no reflection at runtime. The class you write is `partial`. The generator fills in the missing part.

This page installs the library and maps one order from end to end. The speed and memory comparison with AutoMapper is a separate page: [Comparison](./Chd.Mapping.Comparison.md).

## Contents

- [Installation](#installation)
- [Define the two types](#define-the-two-types)
- [Properties with the same name](#properties-with-the-same-name)
- [A calculated property](#a-calculated-property)
- [Open the generated code](#open-the-generated-code)
- [Lists](#lists)
- [Errors the compiler catches](#errors-the-compiler-catches)
- [Run the sample](#run-the-sample)

## Installation

The package is enough. You do not add a separate Fody or analyzer reference. The generator ships inside the package.

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

The attributes live in `Chd.Mapping.Abstractions`.

```csharp
using Chd.Mapping.Abstractions;
```

There is no service registration in `Program.cs`. There is no line that corresponds to `AddAutoMapper`.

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

The words in the expression are properties of the other type. A single quote becomes a double quote in the generated code, so `Name + ' ' + Surname` becomes `" "`.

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

The failure happens at build time.

| What you see | When |
|---|---|
| “Class must be `partial`” | The class with `[MapTo]` is not `partial` |
| “This name is not on the other type” | A name in the expression is not a property of the other type |
| “This expression is not valid C#” | A parenthesis or the spelling is broken |

The typo is marked on the attribute, not inside the generated file. A word such as `FullNam` puts the caret on that word.

## Run the sample

The ready types and the BenchmarkDotNet run live in `Chd.Mapping.Bechmark`. `OrderDto` there uses the attributes on this page.

```bash
cd Chd.Mapping.Bechmark
dotnet run -c Release
```

Release is required. A Debug run does not show the generator's cost. The program runs `MappingBenchmark`. The collection measurement is `CollectionBenchmark` in the same project. To run that one, add `BenchmarkRunner.Run<CollectionBenchmark>()` in `Program.Main`.

The two measured paths are the CHD implicit conversion and the AutoMapper profile that computes the same values with `ForMember` at runtime.

What the numbers mean, and when to pick each path, is in [Comparison](./Chd.Mapping.Comparison.md).

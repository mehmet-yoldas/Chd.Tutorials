# Chd.AutoUI.EF Reference

Detailed reference for [Chd.AutoUI.EF](https://www.nuget.org/packages/Chd.AutoUI.EF/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.AutoUI.EF.svg)](https://www.nuget.org/packages/Chd.AutoUI.EF/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.AutoUI.EF.svg)](https://www.nuget.org/packages/Chd.AutoUI.EF/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![npm](https://img.shields.io/npm/v/qp-auto-ui-react.svg)](https://www.npmjs.com/package/qp-auto-ui-react)

Register a single generic repository and use it for the CRUD data-access code of every entity.

---

## Table of Contents

- [About](#-about)
- [Features](#features)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
  - [1. Create Your Entity](#1-create-your-entity)
  - [2. Register in Program.cs](#2-register-in-programcs)
  - [3. Inject and Use in a Controller](#3-inject-and-use-in-a-controller)
- [IGenericRepository Interface](#igenericrepository-interface)
- [Filtering with FindAsync](#filtering-with-findasync)
- [Extending the Repository](#extending-the-repository)
- [Related CHD Packages](#-related-chd-packages)

---

## 🧐 About

**Chd.AutoUI.EF** provides a generic repository implementation built on EF Core. It is designed to pair with [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) but works independently in any ASP.NET Core project.

The motivation is simple: in CRUD-heavy applications you end up writing the same data-access code over and over — `GetAll`, `GetById`, `Add`, `Update`, `Delete`. This package puts all of that behind a single generic interface. You register it once and DI takes care of injecting the right `DbSet<T>` for each entity.

---

## Features

- One registration covers all entity types via open generics (`IGenericRepository<>`)
- Full async support — all methods return `Task`
- `FindAsync` accepts LINQ expressions for filtered queries without raw SQL
- Works with any EF Core-supported database (PostgreSQL, SQL Server, SQLite, MySQL, etc.)
- Supports different ID types: `int`, `long`, `Guid`, or any other type EF Core understands
- `GenericRepository<T>` is designed to be extended — inherit and add entity-specific methods

---

## 📦 Installation

Install the package with the .NET CLI. EF Core and a database provider are installed separately.

```bash
dotnet add package Chd.AutoUI.EF --version 10.0.9
```

EF Core and a database provider are required separately:

```bash
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL   # PostgreSQL
# or
dotnet add package Microsoft.EntityFrameworkCore.SqlServer  # SQL Server
# or
dotnet add package Microsoft.EntityFrameworkCore.Sqlite     # SQLite
```

For the React components: `npm install qp-auto-ui-react` ([npm](https://www.npmjs.com/package/qp-auto-ui-react))

---

## 🚀 Quick Start

### 1. Create Your Entity

The repository works with any entity class that EF Core can map.

```csharp
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
```

### 2. Register in Program.cs

Register the application context, point the base `DbContext` at it, and register the open generic repository once for all entities.

```csharp
using Chd.AutoUI.EF.Services;
using Microsoft.EntityFrameworkCore;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// GenericRepository<T> takes the base DbContext type
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<AppDbContext>());

// One line registers IGenericRepository<T> for any entity type
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

### 3. Inject and Use in a Controller

Inject `IGenericRepository<Product>` and call its async methods. Add, update and delete save changes immediately.

```csharp
using Chd.AutoUI.EF.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IGenericRepository<Product> _repo;

    public ProductsController(IGenericRepository<Product> repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _repo.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _repo.GetByIdAsync(id);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Product product) =>
        CreatedAtAction(nameof(GetById), new { id = product.Id }, await _repo.AddAsync(product));

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] Product product)
    {
        if (id != product.Id) return BadRequest();
        return Ok(await _repo.UpdateAsync(product));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id) =>
        await _repo.DeleteAsync(id) ? Ok() : NotFound();
}
```

The same controller pattern applies to every other entity — just change the type parameter.

---

## IGenericRepository Interface

`IGenericRepository<TEntity>` defines the async CRUD methods implemented by `GenericRepository<TEntity>`.

```csharp
public interface IGenericRepository<TEntity> where TEntity : class
{
    /// <summary>Returns the entity with the given primary key, or null if not found.</summary>
    Task<TEntity?> GetByIdAsync(object id);

    /// <summary>Returns all records in the table.</summary>
    Task<List<TEntity>> GetAllAsync();

    /// <summary>Returns records matching the given LINQ expression.</summary>
    Task<List<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);

    /// <summary>Adds a new record and returns the saved entity (with generated Id).</summary>
    Task<TEntity> AddAsync(TEntity entity);

    /// <summary>Updates an existing record and returns the saved entity.</summary>
    Task<TEntity> UpdateAsync(TEntity entity);

    /// <summary>Deletes the record with the given primary key. Returns true if deleted, false if not found.</summary>
    Task<bool> DeleteAsync(object id);

    /// <summary>Returns the total row count for the table.</summary>
    Task<int> CountAsync();
}
```

---

## Filtering with FindAsync

`FindAsync` accepts any LINQ predicate expression, so you can do most queries without stepping outside the repository. The queries below use `CategoryId` and `IsFeatured` as additional properties on `Product`:

```csharp
// Active products with stock above a threshold
var available = await _repo.FindAsync(p => p.IsActive && p.Stock > 0);

// By exact match
var electronics = await _repo.FindAsync(p => p.CategoryId == 3);

// Contains search on a string field
var results = await _repo.FindAsync(p => p.Name.Contains("Phone"));

// Combine conditions
var featured = await _repo.FindAsync(p => p.IsActive && p.IsFeatured && p.Price < 1000);
```

For queries that require `Include`, custom ordering, or pagination, extend the repository (see below).

---

## Extending the Repository

When you need queries beyond what `FindAsync` covers, inherit from `GenericRepository<T>`. This example assumes `Product` has a `CategoryId` property and a `Category` navigation property:

```csharp
public class ProductRepository : GenericRepository<Product>
{
    public ProductRepository(AppDbContext context) : base(context) { }

    public async Task<List<Product>> GetLowStockAsync(int threshold) =>
        await _dbSet
            .Where(p => p.IsActive && p.Stock < threshold)
            .OrderBy(p => p.Stock)
            .ToListAsync();

    public async Task<List<Product>> GetByCategoryAsync(int categoryId) =>
        await _dbSet
            .Include(p => p.Category)
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .ToListAsync();

    public async Task<(List<Product> Items, int Total)> GetPagedAsync(int page, int pageSize) =>
        (
            await _dbSet.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            await _dbSet.CountAsync()
        );
}
```

Register the custom repository for `Product` specifically — DI will use it for that type and fall back to the generic implementation for everything else:

```csharp
// Specific entity uses the extended repository
builder.Services.AddScoped<IGenericRepository<Product>, ProductRepository>();

// All other entities use the generic implementation
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

---

## 🔗 Related CHD Packages

| Project | Description |
|---|---|
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | Attribute-driven UI metadata for .NET |
| [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) | React components for dynamic forms and grids |
| [AutoUI Tutorial](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/AutoUI/Chd.Pos.Api) | Full POS tutorial using Chd.AutoUI |
| [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | All CHD tutorials, benchmarks and test projects |

---

## 📄 License

MIT

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).


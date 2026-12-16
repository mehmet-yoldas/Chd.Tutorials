# Chd.Pos.Api – Point of Sale Demo

A real-world demo showing [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI), [Chd.AutoUI.EF](https://www.nuget.org/packages/Chd.AutoUI.EF), and [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) working together in a complete application.

---

## 📝 Table of Contents

- [About](#about)
- [What Is Included](#what-is-included)
- [Project Structure](#project-structure)
- [Requirements](#requirements)
- [Quick Start](#quick-start)
  - [1. Start PostgreSQL](#1-start-postgresql)
  - [2. Run the API](#2-run-the-api)
  - [3. Start the Frontend](#3-start-the-frontend)
- [Authentication Setup](#authentication-setup)
  - [IUserTokenProvider Implementation](#iusertokenprovider-implementation)
  - [Demo Credentials](#demo-credentials)
- [Program.cs Walkthrough](#programcs-walkthrough)
- [Permission Management Example](#permission-management-example)
- [API Endpoints](#api-endpoints)
- [Configuration](#configuration)
- [Technologies](#technologies)
- [Libraries Used in This Demo](#libraries-used-in-this-demo)
  - [Chd.AutoUI](#chdautoui-in-this-demo)
  - [Chd.Security](#chdsecurity-in-this-demo)
  - [Chd.Mapping.Roslyn](#chdmappingroslyn-in-this-demo)
  - [Chd.Logging](#chdlogging-in-this-demo)
  - [Chd.Caching](#chdcaching-in-this-demo)
  - [Chd.Migrations](#chdmigrations-in-this-demo)
- [Related Projects](#related-projects)

---

## About

Chd.Pos is a Point of Sale demo built with the CHD AutoUI framework. The domain is intentionally kept simple — the goal is to show the minimum wiring required to get metadata-driven CRUD working end-to-end with JWT authentication and role-based permissions. It is not a production POS system.

---

## 📦 What Is Included

- Product, category, customer, and supplier management
- Sales and sale items (invoice lines)
- Stock movement tracking
- JWT-based authentication via `IUserTokenProvider`
- Metadata and identity endpoints auto-registered by `Chd.AutoUI`
- Generic repository pattern via `Chd.AutoUI.EF`
- Role-based permissions demonstrated on all entities
- PostgreSQL with EF Core migrations
- Swagger for API exploration
- Serilog for structured logging

---

## 🏗️ Project Structure

```
Chd.Pos/
├── Chd.Pos.Core/
│   ├── Entities/
│   │   └── PosEntities.cs        # Product, Category, Customer, Sale, SaleItem...
│   └── DTOs/
│       └── PosDTOs.cs            # ProductDto, CategoryDto... with AutoUI attributes
└── Chd.Pos.Api/
    ├── Controllers/
    │   ├── ProductsController.cs
    │   ├── CategoriesController.cs
    │   ├── CustomersController.cs
    │   ├── SalesController.cs
    │   └── ...
    ├── Data/
    │   └── PosDbContext.cs
    ├── Migrations/
    ├── UserRepoesitory.cs        # IUserTokenProvider — demo authentication
    ├── Program.cs
    └── appsettings.json
```

---

## ⚙️ Requirements

- .NET 8 SDK
- Node.js 18+ (for the React frontend)
- Docker Desktop (for PostgreSQL)

---

## 🚀 Quick Start

### 1. Run the demo

Start `Chd.Demo.Launcher` and choose Chd Auto UI. Docker Desktop has to be running. The demo uses the same PostgreSQL server as the Workflow demo and creates the `chd_pos` database itself.

To run the API on its own:

```powershell
cd AutoUI/Chd.Pos.Api
dotnet run
```

- API: `http://localhost:5218`
- Swagger: `http://localhost:5218/swagger`

### 2. Start the Frontend

```powershell
cd AutoUI/Chd.Pos.Web.Local.Npm
npm install
npm start
```

Frontend: `http://localhost:3000`

---

## 🔐 Authentication Setup

### IUserTokenProvider Implementation

The demo uses a minimal `UserRepoesitory` class that implements `IUserTokenProvider`. This is the only thing you need to implement for authentication — the login endpoint, JWT signing, and token issuance are all handled internally by `UseAutoUI`.

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

// In a real application, inject your DbContext and use proper password hashing.
// This demo uses a fixed password for simplicity.
class UserRepoesitory : IUserTokenProvider
{
    public Task<UserDTO?> GetUserTokenInfoAsync(UserModel model)
    {
        if (model.Password != "test")
            return Task.FromResult<UserDTO?>(null);

        var roles = model.UserName switch
        {
            "Admin"   => new List<string> { "User", "Admin" },
            "Manager" => new List<string> { "User", "Manager" },
            "User"    => new List<string> { "User" },
            _         => new List<string>()
        };

        if (!roles.Any())
            return Task.FromResult<UserDTO?>(null);

        return Task.FromResult<UserDTO?>(new UserDTO
        {
            UserName = model.UserName,
            Roles = roles,
            ExpirationSecond = 50000000
        });
    }
}
```

**In a real application you would:**
1. Inject `DbContext` (or a user service) via the constructor
2. Look up the user by username
3. Verify the password against a stored hash (bcrypt, PBKDF2, etc.)
4. Load roles from the database
5. Return `null` for any authentication failure

### Demo Credentials

| Username | Password | Roles |
|---|---|---|
| Admin | test | User, Admin |
| Manager | test | User, Manager |
| User | test | User |

---

## 🔧 Program.cs Walkthrough

```csharp
using Chd.AutoUI.Extensions;
using Chd.Pos.Api.Data;
using Chd.Pos.Core.DTOs;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Structured logging with Serilog
var logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File("logs/application-log.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(logger);

// Database
builder.Services.AddDbContext<PosDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Generic repository — one line for all entities
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Allow requests from the React dev server
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:3000", "http://localhost:5218")
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// UseAutoUI<UserRepoesitory> does all of this in one call:
//   1. Registers UserRepoesitory as IUserTokenProvider in DI
//   2. Configures JWT middleware (UseJwtTokenAuthorization)
//   3. Calls UseAuthentication() and UseAuthorization()
//   4. Registers GET  /api/metadata
//   5. Registers GET  /api/metadata/{entityName}
//   6. Registers GET  /api/me
//   7. Registers POST /api/account/login
var app = builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
```

> **Important:** Do not call `app.UseAuthentication()` or `app.UseAuthorization()` yourself after `UseAutoUI` — the method already does it internally in the correct middleware order.

---

## 🔐 Permission Management Example

Permissions are defined in the DTO via attributes. The role strings you use here must match the roles returned by your `IUserTokenProvider`.

```csharp
// Chd.Pos.Core/DTOs/PosDTOs.cs

[AutoCRUD(Title = "Products", Icon = "shopping-bag", Route = "/products")]
[CreatePermission("Admin", "Manager")]   // Admins and Managers can create
[UpdatePermission("Admin", "Manager")]   // Admins and Managers can edit
[DeletePermission("Admin")]              // Only Admins can delete
public class ProductDto
{
    [GridColumn(Order = 1, Width = 80)]
    [FormField(ReadOnly = true)]
    public int Id { get; set; }

    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true, MaxLength = 200, Order = 1)]
    public string Name { get; set; } = string.Empty;

    [GridColumn(Order = 3, Width = 150, Format = "currency")]
    [FormField(Label = "Price", Type = FieldType.Number, Required = true, Order = 2)]
    public decimal Price { get; set; }
}
```

When a user logged in as `Manager` views the Products page:
- ✅ They can see the list
- ✅ They can create new products
- ✅ They can edit existing products
- ❌ Delete button is hidden (requires `Admin`)

The React component (`DynamicGrid`) reads the `permissions` field from the metadata and compares it against the current user's roles from `/api/me`. No extra React code is needed.

---

## 🌐 API Endpoints

### Auto-registered by Chd.AutoUI

```bash
# Get metadata for all entities
GET /api/metadata

# Get metadata for a specific entity
GET /api/metadata/ProductDto

# Current user info (requires JWT)
GET /api/me

# Get a JWT token
POST /api/account/login
Content-Type: application/json
{"UserName": "Admin", "Password": "test"}
```

### CRUD Controllers (example — Products)

```bash
# List all
GET /api/products

# Get one
GET /api/products/1

# Create
POST /api/products
Content-Type: application/json
{"name": "iPhone 15", "price": 999.99, "stock": 50, "categoryId": 1}

# Update
PUT /api/products/1
Content-Type: application/json
{"id": 1, "name": "iPhone 15 Pro", "price": 1199.99, "stock": 45, "categoryId": 1}

# Delete
DELETE /api/products/1
```

The same pattern applies to `/api/categories`, `/api/customers`, `/api/suppliers`, `/api/sales`, and `/api/saleitems`.

---

## ⚙️ Configuration

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=chd_pos;Username=postgres;Password=postgres"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

Do not commit real credentials. Use environment variables or .NET user secrets in development:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=...;..."
```

---

## 🛠️ Technologies

| Layer | Technology |
|---|---|
| Runtime | .NET 8 |
| Web framework | ASP.NET Core Web API |
| ORM | Entity Framework Core 8 |
| Database | PostgreSQL (Npgsql) |
| Authentication | JWT (via Chd.Security) |
| UI metadata | Chd.AutoUI |
| Data access | Chd.AutoUI.EF |
| Logging | Serilog |
| Frontend | React 18, TypeScript, chd-auto-ui-react |
| API docs | Swagger / OpenAPI |

---

## Libraries Used in This Demo

The POS projects reference these Chd packages: [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) and [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) in `Chd.Pos.Core`, and [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) in `Chd.Pos.Api`. [Chd.Security](https://www.nuget.org/packages/Chd.Security) is not referenced directly; its types arrive through Chd.AutoUI. Each library has its own subsection below. The `Program.cs` shown here is the real file from `Chd.Pos.Api`.

### Chd.AutoUI in this demo

**Where it is wired.** `Program.cs` makes one call. It scans the assembly that contains `ProductDto` for UI classes and takes the user lookup from `UserRepoesitory`:

```csharp
var app = builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);
```

**What it does here.** The four DTOs in `Chd.Pos.Core/DTOs/PosDTOs.cs` (`ProductDto`, `CategoryDto`, `CustomerDto`, `SupplierDto`) carry `[AutoCRUD]`. `ProductDto` also sets who may create, update and delete, and each property says how it appears in the grid and the form:

```csharp
[AutoCRUD(Title = "Products", Icon = "shopping-bag", Route = "/products", Description = "Manage your product inventory")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
[MapTo(typeof(Product))]
public partial class ProductDto
{
    [GridColumn(Order = 2, Width = 200)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true, MaxLength = 100, Placeholder = "Enter product name", Order = 1)]
    public string Name { get; set; } = string.Empty;
    // ...
}
```

The metadata endpoints and the React screen come from these attributes; see [Auto-registered by Chd.AutoUI](#auto-registered-by-chdautoui) and [Permission Management Example](#-permission-management-example) above.

**See it working.** Run menu **1** and open http://localhost:4000. The Products, Categories, Customers and Suppliers pages are drawn from the attributes. Open http://localhost:5218/api/metadata to see the same description as JSON.

### Chd.Security in this demo

**Where it is wired.** There is no `Chd.Security` reference in the project files. The package arrives through `Chd.AutoUI`, and the demo uses its types in `Repositories/UserRepoesitory.cs`:

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

class UserRepoesitory : IUserTokenProvider
{
    public Task<UserDTO?> GetUserTokenInfoAsync(UserModel userDTO)
    {
        var userResultDto = new UserDTO { Roles = new(), UserName = userDTO.UserName, ExpirationSecond = 50000000 };
        if (userDTO.Password != "test")
            return Task.FromResult<UserDTO?>(null);
        // ... "Admin" gets User and Admin, "Manager" gets User and Manager, "User" gets User ...
        return Task.FromResult<UserDTO?>(userResultDto);
    }
}
```

**What it does here.** `UserModel` is the sign-in request and `UserDTO` is the answer: the user name, the roles and how long the token lives. The token itself is issued for you; see [IUserTokenProvider Implementation](#iusertokenprovider-implementation). The roles returned here are the ones compared with `[CreatePermission]`, `[UpdatePermission]` and `[DeletePermission]`.

**See it working.** Run menu **1** and sign in as `Admin`, `Manager` or `User` with the password `test`; the buttons you see follow the roles.

### Chd.Mapping.Roslyn in this demo

**Where it is wired.** `Chd.Pos.Core` references the package, and each DTO is a `partial` class marked with `[MapTo]`:

```csharp
[MapTo(typeof(Product))]
public partial class ProductDto
```

**What it does here.** The project has no hand-written conversion between a DTO and its entity. The controllers simply assign one to the other, and the assignment is generated when the project is built:

```csharp
ProductDto dto = p;                 // ProductsController.GetAll: entity to DTO
Product product = dto;              // ProductsController.Create: DTO to entity
Customer customer = dto;            // CustomersController.Create
```

The same pattern is used for `Category`, `Customer` and `Supplier` in their controllers.

**See it working.** Search `Chd.Pos.Core` for `implicit operator`: there is none. Add a product on the Products page and the controller maps the posted DTO to `Product` with `Product product = dto;` before saving.

### Chd.Logging in this demo

**Where it is wired.** `Program.cs` creates the log folder and enables the logger once after the app is built:

```csharp
Directory.CreateDirectory("logs");
app.UseLogger();
```

`appsettings.json` names the application, the file and the Graylog address (port 3335):

```json
"LogConfig": {
  "ApplicationName": "Chd.Pos",
  "Server": "localhost",
  "Port": "3335",
  "Path": "logs/chd-pos.txt",
  "PathFormat": "logs/chd-pos-.txt"
}
```

**What it does here.** The attribute `[Logged]` is on all five actions of `ProductsController`: list, get by id, create, update and delete. This is the list action:

```csharp
[HttpGet]
[Logged]
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll()
```

The other controllers do not use `[Logged]`.

**See it working.** Run menu **1**, open the Products page, and open the `logs` folder of `AutoUI/Chd.Pos.Api`. A file named like `chd-pos<date>.txt` is written there, and each product call appears in it. Graylog events are sent to port 3335 as configured above.

### Chd.Caching in this demo

**Where it is wired.** `Program.cs` turns Redis on once, and `appsettings.json` gives the address:

```csharp
app.UseRedis();
```

```json
"Redis": { "Url": "localhost:3334" }
```

**What it does here.** `ProductsController.GetAll` caches the product list for 30 seconds under the key `products`. Create, update and delete clear that key:

```csharp
[HttpGet]
[Logged]
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll() { ... }

[HttpPost]
[Logged]
[UnCache("products")]
public async Task<ActionResult<ProductDto>> Create([FromBody] ProductDto dto) { ... }
```

`Update` and `Delete` carry the same `[UnCache("products")]`.

**See it working.** Call `GET http://localhost:5218/api/products` twice within 30 seconds. The console line `Fetching all products.` is written only by the first call, because the second one is answered from Redis without running the method. Add or edit a product and call it again: the line appears again, because the key was cleared.

### Chd.Migrations in this demo

**Where it is wired.** `Program.cs` applies the migrations in the API assembly to the PostgreSQL database named by `DefaultConnection` (database `chd_pos`):

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");
```

**What it does here.** The Chd migrations are the FluentMigrator classes in `Chd.Pos.Api/Migrations/Chd/`. `SchemaChanges1.cs` creates the tables and `DataChanges1.cs` inserts the sample suppliers, categories, customers and products:

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
    public override void Up()
    {
        Create.Table("Suppliers")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            // ...
    }
}
```

`PosDatabaseBootstrap.EnsureAsync` runs before that. It starts PostgreSQL and Redis with Docker when they are not running and creates the `chd_pos` database if it is missing, so the migrations have a database to work on. The `Migrations` folder also holds EF Core migration files next to the Chd ones; the Chd registration above is the one `Program.cs` runs.

**See it working.** Run menu **1** on a clean machine. The first start creates `chd_pos` and fills it with the sample products, and the Products page is not empty.

---

## 🔗 Related Projects

| Project | Description |
|---|---|
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | NuGet package providing metadata generation and authentication |
| [Chd.AutoUI.EF](https://www.nuget.org/packages/Chd.AutoUI.EF) | Generic EF Core repository used in the controllers |
| [chd-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) | React package that renders the UI from the metadata |
| [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | All CHD tutorials, benchmarks, and test projects |

---

## 📄 License

MIT




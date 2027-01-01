# Chd.Common Reference

Detailed reference for [Chd.Common](https://www.nuget.org/packages/Chd.Common/). The package README covers installation and one example of each feature.

## Contents

- [About](#about)
- [Why Chd.Common?](#why-chdcommon)
- [Installation](#installation)
- [JSON Configuration (DateOnly/TimeOnly Support)](#json-configuration-dateonlytimeonly-support)
- [String Extensions](#string-extensions)
- [Enum Extensions](#enum-extensions)
- [Configuration Extensions](#configuration-extensions)
- [Entity Framework Core Authorization Entities](#entity-framework-core-authorization-entities)
- [Network Utilities](#network-utilities)
- [Cryptography Utilities](#cryptography-utilities)
- [Exception and Hierarchy Extensions](#exception-and-hierarchy-extensions)
- [Tutorials](#tutorials)
- [API Reference](#api-reference)
- [Entity Schema](#entity-schema)
- [Configuration Examples](#configuration-examples)
- [FAQ](#-faq)
- [Troubleshooting](#troubleshooting)
- [Performance Benchmarks](#performance-benchmarks)
- [Best Practices](#best-practices)
- [Package Dependencies](#package-dependencies)
- [Contributing](#contributing)
- [📄 License](#-license)
- [🔗 Related CHD Packages](#-related-chd-packages)
- [Support](#support)
- [✍️ Authors](#-authors)

## About

Chd.Common provides extensions and utilities for .NET 8, .NET 10 and .NET Standard 2.0. It is used across 18+ production applications.

### Features

- JSON serialization: `DateOnly` and `TimeOnly` converters for controllers, minimal APIs and Swagger
- Security: AES encryption, MD5 hashing and Base64 encoding
- Configuration: strongly typed reading of `appsettings.json`
- Entity Framework: predefined User, Role and Application authorization entities
- String processing: parsing, encryption and manipulation extensions
- Network utilities: client IP detection from `X-Forwarded-For` or the connection
- Enum extensions: descriptions, flag operations and parsing from strings

### Who is it for?

- ASP.NET Core developers building Razor Pages, Web APIs or Minimal APIs
- Teams that want consistent infrastructure across multiple projects
- Projects that need authentication, configuration or data processing helpers

## Why Chd.Common?

### The problem

Without a shared library, each project repeats the same JSON, encryption and parsing code:

```csharp
// Every project repeats this:
services.AddControllers().AddJsonOptions(options => {
    options.JsonSerializerOptions.Converters.Add(new TimeOnlyJsonConverter());
    // ... 50 more lines of configuration
});

// Copy-pasted cryptography code
public string Encrypt(string text) {
    using var aes = Aes.Create();
    // ... 30 lines of crypto setup
}

// Manual string parsing every time
var parts = html.Split("<div>")[1].Split("</div>")[0]; // Fragile!
```

### The solution

Chd.Common provides helpers for the same tasks. The parsing rule below reads the content of a leading `<div>` element:

```csharp
using Chd.Common.Utils.StringParser;

// Configure JSON converters
builder.Services.AddDateOnlyTimeOnlyStringConverters();

// AES encryption
using var crypto = new Cryptography("myKey");
string encrypted = crypto.Encrypt("secret");
string decrypted = crypto.Decrypt(encrypted);

// String parsing
var result = html.ParseAsStrings(new List<FID> {
    new FID { Begin = '>', End = '<', Name = "content", WhiceIterator = 1 }
});
```

### Comparison

| Problem | Without Chd.Common | With Chd.Common |
|---------|-------------------|-----------------|
| DateOnly/TimeOnly JSON Support | Converter and options setup in every project | 1 line: `.AddDateOnlyTimeOnlyStringConverters()` |
| Encryption | Copy-paste crypto code, forget salt/IV | `"text".Encrypt(key)` - AES encryption |
| Configuration Reading | Manual section lookup and error messages | `GetEnvirementVariables<T>()` - typed settings |
| String Parsing | Complex regular expressions and chains of Split() calls | `ParseAsStrings()` - declarative parsing |
| Enum Descriptions | Manual reflection for every enum | `myEnum.GetDescription()` |
| EF Core Auth Entities | Design from scratch, forget foreign keys | Ready-made User/Role/Application entities |
| Client IP Detection | X-Forwarded-For, proxy headers, edge cases | `NetworkUtils.GetClientIPAddress(context)` |
| Base64/MD5/Encryption | Find StackOverflow snippets, hope they work | Built-in extension methods |

The package is used by 18+ CHD libraries. It reads `appsettings.json` into typed objects and includes Entity Framework Core entities for users, roles and applications. Besides Microsoft packages, it depends on Newtonsoft.Json and Swashbuckle; see [Package Dependencies](#package-dependencies).

## Installation

Install Chd.Common with the .NET CLI:

```bash
dotnet add package Chd.Common --version 10.1.1
```

NuGet Package Manager:

```powershell
Install-Package Chd.Common -Version 10.1.1
```

Package Reference (.csproj):

```xml
<PackageReference Include="Chd.Common" Version="10.1.1" />
```

## JSON Configuration (DateOnly/TimeOnly Support)

Register the converters once to configure both MVC and minimal APIs. The registration can be placed before or after `AddControllers()`.

```csharp
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddDateOnlyTimeOnlyStringConverters();
```

What this does:
- Adds `TimeOnlyJsonConverter` to `Microsoft.AspNetCore.Mvc.JsonOptions` and `Microsoft.AspNetCore.Http.Json.JsonOptions`
- `DateOnly` uses the built-in System.Text.Json converter on .NET 8 and .NET 10

The older `JsonOptions.UseDateOnlyTimeOnlyStringConverters()` and `MvcOptions.UseDateOnlyTimeOnlyStringConverters()` methods are obsolete. Use `AddDateOnlyTimeOnlyStringConverters()` instead.

Add the following to describe both types as strings in Swagger:

```csharp
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddSwaggerGen(options => options.UseDateOnlyTimeOnlyStringConverters());
```

### Example API response

This class contains one value of each type:

```csharp
public class Event
{
    public DateOnly Date { get; set; } = new DateOnly(2024, 12, 25);
    public TimeOnly Time { get; set; } = new TimeOnly(14, 30);
}
```

With the default web JSON options, `GET /api/events` returns:

```json
{
  "date": "2024-12-25",
  "time": "14:30:00.0000000"
}
```

## String Extensions

These extensions are in the global namespace. `ParseAsStrings()` and `ParseAsNumerics()` take `FID` rules, which are in `Chd.Common.Utils.StringParser`.

### Encryption and Hashing

These extensions encrypt a string, encode it as Base64 and compute an MD5 hash. The encryption extensions create one shared `Cryptography` instance from the key in the first call and ignore keys passed later. Use separate `Cryptography` instances for different keys.

```csharp
// AES encryption
string secret = "MyPassword123";
string encrypted = secret.Encrypt("mySecretKey2024");
string decrypted = encrypted.Decrypt("mySecretKey2024");

Console.WriteLine(encrypted);  // Base64 encoded
Console.WriteLine(decrypted);  // MyPassword123

// Base64 encoding (UTF-8)
string base64 = "Hello World".ToBase64Encode();  // "SGVsbG8gV29ybGQ="
string decoded = base64.ToBase64Decode();        // "Hello World"

// MD5 hash (ASCII, uppercase hex)
string hash = "admin@example.com".ToMd5();  // "E64C7D89F26BD1972EFA854D13D7DD61"
```

Default encryption details (for AES-GCM, see [Cryptography Utilities](#cryptography-utilities)):
- AES-256 with `Aes.Create()` and PBKDF2 key derivation
- Hardcoded 13-byte salt, which cannot be changed
- 2000 iterations with SHA1
- The IV is derived together with the key, so the same text and key always produce the same ciphertext

### JSON Serialization

`ToJson()` and both `ToObject()` overloads use Newtonsoft.Json. Pass `true` to `ToJson()` for indented output.

```csharp
using Chd.Common.Entities;

string json = new Role { Id = 1, Name = "Admin", Description = "Administrator" }.ToJson();

Role? obj = json.ToObject<Role>();           // Generic
object? other = json.ToObject(typeof(Role)); // Non-generic
```

### String Parsing

`ParseAsStrings()` reads text between pairs of characters defined by `FID` rules. `Begin` and `End` are single characters, and `Name` is the key in the returned dictionary.

```csharp
using Chd.Common.Utils.StringParser;

string html = "<div>[John]</div><div>(30)</div>";

var rules = new List<FID>
{
    new FID { Begin = '[', End = ']', Name = "name", WhiceIterator = 1 },
    new FID { Begin = '(', End = ')', Name = "age", WhiceIterator = 2 }
};

// Parse as strings
Dictionary<string, string> strings = html.ParseAsStrings(rules);
Console.WriteLine(strings["name"]);  // "John"

// Parse as numbers
Dictionary<string, double> numbers = html.ParseAsNumerics(new List<FID>
{
    new FID { Begin = '(', End = ')', Name = "age", WhiceIterator = 1 }
});
Console.WriteLine(numbers["age"]);   // 30
```

Each rule continues after the previous value, and the delimiter count carries over between rules. Set `WhiceIterator` to 1, 2, 3 and so on, in the order the values appear. `ParseAsStrings()` processes the rules sorted by `WhiceIterator`.

⚠️ If a rule finds no matching delimiters, the parser stores the previous rule's value under that name. `ParseAsNumerics()` converts every rule it receives with `double.Parse()`, so pass only numeric rules.

#### Parsing an invoice

The same rules can read fields from an email body when each field is enclosed in delimiter characters:

```csharp
using System.Globalization;
using Chd.Common.Utils.StringParser;

string emailBody = @"
    Invoice #[INV-001]
    Amount: $(1,250.00)
    Due Date: {2024-12-31}
";

var invoiceRules = new List<FID>
{
    new FID { Begin = '[', End = ']', Name = "invoiceNo", WhiceIterator = 1 },
    new FID { Begin = '(', End = ')', Name = "amount", WhiceIterator = 2 },
    new FID { Begin = '{', End = '}', Name = "dueDate", WhiceIterator = 3 }
};

var data = emailBody.ParseAsStrings(invoiceRules);
decimal amount = decimal.Parse(data["amount"], CultureInfo.InvariantCulture); // 1250.00
```

### Other String Utilities

`BetweensTwoString()` returns the text after each occurrence of the starting delimiter. It cuts each result at every ending delimiter, keeping the part before it.

```csharp
// Extract text between delimiters
string html = "<a href='#'>Link 1</a> <a href='#'>Link 2</a>";
List<string> links = html.BetweensTwoString("<a href='", "'>", "</a>");
// Returns: ["#", "#"]

// Join list with commas
var tags = new List<string> { "csharp", "dotnet", "webapi" };
string joined = tags.AddComma();  // "csharp,dotnet,webapi"
```

## Enum Extensions

These global extensions read enum descriptions and manipulate flag values. `GetDescription()` returns the enum name if the member has no `DescriptionAttribute`.

```csharp
using System.ComponentModel;

public enum OrderStatus
{
    [Description("Pending approval")]
    Pending = 0,

    [Description("Payment confirmed")]
    Confirmed = 1,

    [Description("Shipped to customer")]
    Shipped = 2
}

// Get description
OrderStatus status = OrderStatus.Confirmed;
string desc = status.GetDescription();  // "Payment confirmed"

// Enum flags operations
[Flags]
public enum Permissions
{
    Read = 1,
    Write = 2,
    Delete = 4
}

Permissions userPerms = Permissions.Read | Permissions.Write;
bool canWrite = userPerms.Has(Permissions.Write);   // true
bool isExactly = userPerms.Is(Permissions.Read);    // false

// Add/remove flags
userPerms = userPerms.Add(Permissions.Delete);      // Read | Write | Delete
userPerms = userPerms.Remove(Permissions.Write);    // Read | Delete

// Get all active flags
IEnumerable<Permissions> activeFlags = userPerms.GetFlags();
// Returns: [Permissions.Read, Permissions.Delete]

// Parse from string
Permissions parsed = EnumerationExtensions.ParseEnum("write", Permissions.Read);
// Returns: Permissions.Write (case-insensitive)
```

## Configuration Extensions

`GetEnvirementVariables<T>()` loads the section named after the type into an object. It does not validate the values.

```csharp
public class EmailSettings
{
    public string SmtpHost { get; set; }
    public int SmtpPort { get; set; }
    public string Username { get; set; }
    public string Password { get; set; }
}
```

Name the section in `appsettings.json` after the class:

```json
{
  "EmailSettings": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "noreply@example.com",
    "Password": "app-password"
  }
}
```

Read the section through the application's configuration:

```csharp
var config = builder.Configuration;
EmailSettings emailSettings = config.GetEnvirementVariables<EmailSettings>();

if (emailSettings == null)
{
    // The method already printed this to the console:
    // Configuration section "EmailSettings" was not found in appsettings.json. Add it like this:
    //   "EmailSettings": {
    //     "SmtpHost": "",
    //     "SmtpPort": "",
    //     "Username": "",
    //     "Password": ""
    //   }
}
```

### EnvironmentHelper

Use `EnvironmentHelper` to read configuration without injecting `IConfiguration`.

```csharp
using Chd.Common.Utils;
using Microsoft.Extensions.Configuration;

// Get full configuration
IConfigurationRoot config = EnvironmentHelper.GetConfiguration();

// Get specific section
IConfigurationSection dbSection = EnvironmentHelper.GetSectionFromEnvirementVariables("Database");
string connString = dbSection["ConnectionString"];

// Get strongly-typed config
var emailSettings = EnvironmentHelper.GetConfiguration<EmailSettings>("EmailSettings");

// Environment checks
bool isDev = EnvironmentHelper.IsDeveleopment();  // ASPNETCORE_ENVIRONMENT == "Development"
```

`GetConfiguration()` and `GetConfiguration<T>()` read `appsettings.json` and `appsettings.{environment}.json` from the current directory, then add environment variables. `GetSectionFromEnvirementVariables()` reads the JSON files from the application's base directory, caches them and does not add environment variables.

## Entity Framework Core Authorization Entities

Register the predefined database context to use the User, Role and Application authorization entities. This example uses SQL Server; add the Entity Framework Core package for your database provider.

```csharp
using Chd.Common.Entities;
using Microsoft.EntityFrameworkCore;

builder.Services.AddDbContext<ServiceAuthorizationDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
```

### Adding your own entities

Derive from `ServiceAuthorizationDBContext` to add tables. Its constructor accepts only `DbContextOptions<ServiceAuthorizationDBContext>`, so copy the options into that type as shown below.

```csharp
using Chd.Common.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

public class MyAppDbContext : ServiceAuthorizationDBContext
{
    public MyAppDbContext(DbContextOptions<MyAppDbContext> options)
        : base(ToBaseOptions(options))
    {
    }

    public DbSet<Product> Products { get; set; }

    private static DbContextOptions<ServiceAuthorizationDBContext> ToBaseOptions(DbContextOptions options)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ServiceAuthorizationDBContext>();
        foreach (var extension in options.Extensions)
        {
            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(extension);
        }
        return optionsBuilder.Options;
    }
}
```

Register the derived context in `Program.cs` instead of the base context:

```csharp
using Microsoft.EntityFrameworkCore;

builder.Services.AddDbContext<MyAppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
```

Available entities:

| Entity | Properties | Purpose |
|--------|-----------|---------|
| `User` | `Id`, `Name`, `Email`, `Password`, `Description`, `AuthenticationTypeId`, `Actor` | User accounts with authentication type |
| `Role` | `Id`, `Name`, `Description` | Roles (Admin, User, Manager, etc.) |
| `Application` | `Id`, `Name`, `Description`, `Ip`, `Port`, `TicketExpirationSecond` | Authorization for multiple applications |
| `ApplicationUserRole` | `Id`, `UserId`, `RoleId`, `ApplicationId` | Many-to-many assignment between users, roles and applications |
| `AuthenticationType` | `Id`, `Name` | Authentication methods (Cookie, JWT, OAuth, etc.) |
| `VersionInfo` | `Version`, `AppliedOn`, `Description` | Migration version tracking; keyless in this context |

The package also contains a `UserRole` entity, which has no `DbSet` on `ServiceAuthorizationDBContext`.

### Creating a user and assigning a role

Save the user first so the database generates its ID. The role and the application used below must already exist.

```csharp
using Chd.Common.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var admin = new User
{
    Name = "Admin",
    Email = "admin@example.com",
    Description = "",
    AuthenticationTypeId = 1
};
admin.Password = new PasswordHasher<User>().HashPassword(admin, password);
await dbContext.Users.AddAsync(admin);
await dbContext.SaveChangesAsync();

// Assign role to user in specific application
var assignment = new ApplicationUserRole
{
    UserId = admin.Id,
    RoleId = 1,         // Admin role
    ApplicationId = 1   // Main API
};
await dbContext.ApplicationUserRoles.AddAsync(assignment);
await dbContext.SaveChangesAsync();

// Query user roles
var userRoles = await dbContext.ApplicationUserRoles
    .Include(aur => aur.Role)
    .Include(aur => aur.Application)
    .Where(aur => aur.UserId == admin.Id)
    .ToListAsync();
```

## Network Utilities

`GetClientIPAddress()` returns the whole `X-Forwarded-For` header if it is present. With several proxies, the header can contain a comma-separated list. This Razor Pages example stores the result:

```csharp
using Libary.Common.Utils;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class IndexModel : PageModel
{
    public string ClientIP { get; set; }

    public void OnGet()
    {
        ClientIP = NetworkUtils.GetClientIPAddress(HttpContext);
    }
}
```

The same method works in a minimal API:

```csharp
using Libary.Common.Utils;

app.MapGet("/ip", (HttpContext context) =>
{
    string ip = NetworkUtils.GetClientIPAddress(context);
    return Results.Ok(new { ClientIP = ip });
});
```

It checks:
- `X-Forwarded-For` header (proxies like Nginx, Cloudflare)
- Direct connections (`IHttpConnectionFeature.RemoteIpAddress`)
- Returns `null` if the IP cannot be determined

⚠️ Trust `X-Forwarded-For` only when a trusted reverse proxy removes or overwrites the header sent by the client.

## Cryptography Utilities

Create a `Cryptography` instance to encrypt and decrypt several values with one key.

```csharp
// Create instance with custom key
using var crypto = new Cryptography("myCustomKey2024");

// Encrypt
string encrypted = crypto.Encrypt("SensitiveData");
Console.WriteLine(encrypted);  // Base64 encoded

// Decrypt
string decrypted = crypto.Decrypt(encrypted);
Console.WriteLine(decrypted);  // SensitiveData

// Dispose when done (releases AES resources)
```

Difference from the extension methods:
- `"text".Encrypt(key)` and `"text".Decrypt(key)` share one static instance, created with the first key used in the process.
- `new Cryptography(key)` creates an independent instance. Create one per key and reuse it.

### AES-GCM encryption

On .NET 8 and later, `EncryptV2()` produces authenticated ciphertext with a `v2:` prefix. `Encrypt(string, bool useV2)` selects the same format when `useV2` is `true`.

```csharp
string secretKey = Environment.GetEnvironmentVariable("ENCRYPTION_KEY");
using var crypto = new Cryptography(secretKey);
var cipher = crypto.EncryptV2("sensitive value");
var plain = crypto.Decrypt(cipher);
```

This format uses PBKDF2-SHA256 with 600,000 iterations. The derived key is cached per password, and each message gets a random 12-byte nonce. The salt is fixed. `Encrypt(string)` keeps the default format, and `Decrypt(string)` reads both default and `v2:` values. Null and empty strings are returned unchanged.

## Exception and Hierarchy Extensions

`FromHierarchy()` starts at an object and repeatedly applies a function until the result is null. The exception extensions use it to collect messages from inner exceptions.

```csharp
var exception = new Exception("Outer error", new InvalidOperationException("Inner error"));

string messages = exception.GetAllMessages();       // One message per line
List<string> list = exception.GetAllMessageList();  // ["Outer error", "Inner error"]
IEnumerable<Exception> chain = exception.FromHierarchy(ex => ex.InnerException);
```

## Tutorials

### Razor Pages E-Commerce with Authorization

This tutorial stores users and roles together with the shop's products and orders.

#### Program.cs

Register the JSON converters, the database context, Razor Pages and sessions. The login page below saves the user ID and client IP in the session.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDateOnlyTimeOnlyStringConverters();
builder.Services.AddDbContext<ShopDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddRazorPages();

var app = builder.Build();
app.UseSession();
app.MapRazorPages();
app.Run();
```

#### ShopDbContext.cs

The shop context adds two tables to the authorization entities. See [Adding your own entities](#adding-your-own-entities) for the constructor.

```csharp
using Chd.Common.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

public class ShopDbContext : ServiceAuthorizationDBContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options)
        : base(ToBaseOptions(options))
    {
    }

    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }

    private static DbContextOptions<ServiceAuthorizationDBContext> ToBaseOptions(DbContextOptions options)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ServiceAuthorizationDBContext>();
        foreach (var extension in options.Extensions)
        {
            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(extension);
        }
        return optionsBuilder.Options;
    }
}
```

#### Pages/Login.cshtml.cs

The login page checks the submitted password against the ASP.NET Core Identity hash stored for the user.

```csharp
using Chd.Common.Entities;
using Libary.Common.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public class LoginModel : PageModel
{
    private readonly ShopDbContext _db;

    public LoginModel(ShopDbContext db) => _db = db;

    [BindProperty]
    public string Email { get; set; }

    [BindProperty]
    public string Password { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrEmpty(Password))
            return Page();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == Email);
        if (user == null)
            return Page();

        var result = new PasswordHasher<User>().VerifyHashedPassword(user, user.Password, Password);
        if (result == PasswordVerificationResult.Failed)
            return Page();

        string ip = NetworkUtils.GetClientIPAddress(HttpContext);

        // Create session, redirect to dashboard
        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("LoginIP", ip ?? "");
        return RedirectToPage("/Dashboard");
    }
}
```

#### Pages/Dashboard.cshtml.cs

The dashboard reads the user's roles across all applications.

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public class DashboardModel : PageModel
{
    private readonly ShopDbContext _db;

    public DashboardModel(ShopDbContext db) => _db = db;

    public List<string> UserRoles { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        string userIdValue = HttpContext.Session.GetString("UserId");
        if (userIdValue == null)
            return RedirectToPage("/Login");

        int userId = int.Parse(userIdValue);

        UserRoles = await _db.ApplicationUserRoles
            .Include(aur => aur.Role)
            .Include(aur => aur.Application)
            .Where(aur => aur.UserId == userId)
            .Select(aur => $"{aur.Role.Name} in {aur.Application.Name}")
            .ToListAsync();

        return Page();
    }
}
```

### Web API with Encrypted Configuration

Store the sensitive payment gateway settings as encrypted values in `appsettings.json`.

```json
{
  "PaymentGateway": {
    "ApiKey": "v2:... (encrypted)",
    "MerchantId": "12345",
    "WebhookSecret": "v2:... (encrypted)"
  }
}
```

Add a class named after the configuration section:

```csharp
public class PaymentGateway
{
    public string ApiKey { get; set; }
    public string MerchantId { get; set; }
    public string WebhookSecret { get; set; }
}
```

In `Program.cs`, decrypt the values with the key from an environment variable. `PaymentGatewayClient` and `OrderRequest` represent your own payment client and request type.

```csharp
var builder = WebApplication.CreateBuilder(args);

// Load and decrypt config
var paymentSettings = builder.Configuration.GetEnvirementVariables<PaymentGateway>();
string decryptionKey = Environment.GetEnvironmentVariable("ENCRYPTION_KEY")!;

using var crypto = new Cryptography(decryptionKey);
string apiKey = crypto.Decrypt(paymentSettings.ApiKey);
string webhookSecret = crypto.Decrypt(paymentSettings.WebhookSecret);

builder.Services.AddSingleton(new PaymentGatewayClient(apiKey, webhookSecret));

var app = builder.Build();

// API Endpoint
app.MapPost("/api/orders", async (OrderRequest request, PaymentGatewayClient gateway) =>
{
    // Process payment with decrypted credentials
    var result = await gateway.ProcessPaymentAsync(request.Amount, request.Currency);
    return Results.Ok(result);
});

app.Run();
```

### Multi-Tenant SaaS with Application-Based Authorization

In this example, each `Application` record is a tenant with its own users and roles. The service creates tenants, assigns roles and checks permissions.

```csharp
using Chd.Common.Entities;
using Microsoft.EntityFrameworkCore;

// Scenario: SaaS platform with multiple client applications
// Each client has its own set of users and roles

public class TenantService
{
    private readonly ServiceAuthorizationDBContext _db;

    public TenantService(ServiceAuthorizationDBContext db) => _db = db;

    // Create new tenant (client company)
    public async Task<Application> CreateTenantAsync(string name, string domain)
    {
        var tenant = new Application
        {
            Name = name,
            Description = $"Tenant: {name}",
            Ip = domain,
            Port = "443",
            TicketExpirationSecond = 3600  // 1-hour session
        };

        await _db.Applications.AddAsync(tenant);
        await _db.SaveChangesAsync();
        return tenant;
    }

    // Add user to tenant with role
    public async Task AssignUserToTenantAsync(int userId, int tenantId, string roleName)
    {
        // Get or create role
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null)
        {
            role = new Role { Name = roleName, Description = $"{roleName} access" };
            await _db.Roles.AddAsync(role);
            await _db.SaveChangesAsync();
        }

        // Assign user to tenant with role
        var assignment = new ApplicationUserRole
        {
            UserId = userId,
            RoleId = role.Id,
            ApplicationId = tenantId
        };

        await _db.ApplicationUserRoles.AddAsync(assignment);
        await _db.SaveChangesAsync();
    }

    // Check if user has permission in tenant
    public async Task<bool> HasPermissionAsync(int userId, int tenantId, string requiredRole)
    {
        return await _db.ApplicationUserRoles
            .Include(aur => aur.Role)
            .AnyAsync(aur =>
                aur.UserId == userId &&
                aur.ApplicationId == tenantId &&
                aur.Role.Name == requiredRole);
    }
}
```

Use the service in an endpoint. The request must be authenticated, and the user must have a `UserId` claim.

```csharp
// Usage in API
app.MapGet("/api/tenants/{tenantId}/data", async (
    int tenantId,
    HttpContext context,
    TenantService tenantService) =>
{
    // Get user from session/JWT
    int userId = int.Parse(context.User.FindFirst("UserId")?.Value ?? "0");

    // Check permission
    if (!await tenantService.HasPermissionAsync(userId, tenantId, "Admin"))
    {
        return Results.Forbid();
    }

    // Return tenant-specific data
    return Results.Ok(new { TenantId = tenantId, Data = "Sensitive tenant data" });
});
```

### Scraping and Parsing HTML with String Extensions

This service extracts each product section from an HTML page and reads its fields with multi-character HTML delimiters.

```html
<section class='product'>
  <h2 class='title'>Keyboard</h2>
  <span class='price'>$49.90</span>
  <div class='stock'>12</div>
</section>
```

`BetweensTwoString()` returns one value per occurrence of the starting delimiter. Reading all fields from the same section keeps each product's values together.

```csharp
using System.Globalization;

public class ProductScraperService
{
    private readonly HttpClient _http;

    public ProductScraperService(HttpClient http) => _http = http;

    public async Task<List<Product>> ScrapeProductsAsync(string url)
    {
        string html = await _http.GetStringAsync(url);
        List<string> productBlocks = html.BetweensTwoString("<section class='product'>", "</section>");

        var products = new List<Product>();
        foreach (var productBlock in productBlocks)
        {
            var names = productBlock.BetweensTwoString("<h2 class='title'>", "</h2>");
            var prices = productBlock.BetweensTwoString("<span class='price'>$", "</span>");
            var stocks = productBlock.BetweensTwoString("<div class='stock'>", "</div>");

            if (names.Count > 0 && prices.Count > 0 && stocks.Count > 0)
            {
                products.Add(new Product
                {
                    Name = names[0],
                    Price = decimal.Parse(prices[0], CultureInfo.InvariantCulture),
                    Stock = int.Parse(stocks[0], CultureInfo.InvariantCulture)
                });
            }
        }

        return products;
    }
}
```

`Product` needs `Name`, `Price` and `Stock` properties.

## API Reference

Unless a namespace is listed, the type is in the global namespace.

### Extension Methods

#### IServiceCollection Extensions

These methods in `Microsoft.Extensions.DependencyInjection` configure System.Text.Json and Swagger on .NET 8 and .NET 10.

```csharp
// Configure JSON converters for MVC and minimal APIs
builder.Services.AddDateOnlyTimeOnlyStringConverters();

// Describe DateOnly and TimeOnly as strings in Swagger
builder.Services.AddSwaggerGen(options => options.UseDateOnlyTimeOnlyStringConverters());
```

#### String Extensions

The string extensions are available globally. Parsing with `FID` requires `Chd.Common.Utils.StringParser`.

```csharp
string encrypted = "text".Encrypt("key");
string decrypted = encrypted.Decrypt("key");
string base64 = "text".ToBase64Encode();
string decoded = base64.ToBase64Decode();
string md5 = "text".ToMd5();
string jsonString = myObject.ToJson();
T obj = jsonString.ToObject<T>();
object otherObj = jsonString.ToObject(typeof(T));
List<string> extracted = html.BetweensTwoString("<start>", "<end>");
string joined = stringList.AddComma();
Dictionary<string, string> parsed = text.ParseAsStrings(rules);
Dictionary<string, double> numbers = text.ParseAsNumerics(rules);
```

#### Enum Extensions

`EnumerationExtensions` contains the enum extension methods and the static `ParseEnum()` method.

```csharp
string desc = myEnum.GetDescription();
bool hasFlag = flags.Has(targetFlag);
bool isExact = myEnum.Is(value);
T newFlags = flags.Add(newFlag);
T remainingFlags = flags.Remove(flag);
IEnumerable<T> activeFlags = flags.GetFlags();
T parsed = EnumerationExtensions.ParseEnum<T>("value", defaultValue);
```

#### IConfiguration Extensions

This configuration extension reads the section named after `T`.

```csharp
T settings = configuration.GetEnvirementVariables<T>();
```

### Utility Classes

#### EnvironmentHelper

`Chd.Common.Utils.EnvironmentHelper` reads configuration files and the `ASPNETCORE_ENVIRONMENT` variable.

```csharp
IConfigurationRoot config = EnvironmentHelper.GetConfiguration();
IConfigurationSection section = EnvironmentHelper.GetSectionFromEnvirementVariables("SectionName");
T settings = EnvironmentHelper.GetConfiguration<T>("SectionName");
bool isDev = EnvironmentHelper.IsDeveleopment();
bool isProduction = EnvironmentHelper.IsProduction();
bool isTest = EnvironmentHelper.IsTest();
string environmentName = EnvironmentHelper.Value;
```

#### NetworkUtils

`Libary.Common.Utils.NetworkUtils` is available on .NET 8 and .NET 10.

```csharp
string ip = NetworkUtils.GetClientIPAddress(httpContext);
```

#### Cryptography

`Cryptography` is disposable. Dispose it when you no longer need it.

```csharp
using var crypto = new Cryptography("key");
string encrypted = crypto.Encrypt("text");
string decrypted = crypto.Decrypt(encrypted);

string encryptedV2 = crypto.EncryptV2("text");
string selected = crypto.Encrypt("text", useV2: true);
```

#### ApplicationSettingsBase

`Chd.Common.Containers.ApplicationSettingsBase` tracks whether a library has registered its settings. Call `SetAsRegistered()` during registration. `CheckIsRegistered()` throws an exception if registration has not happened. The flag is static and shared by all derived classes.

```csharp
using Chd.Common.Containers;

public class MySettings : ApplicationSettingsBase
{
    public static void Register()
    {
        // Registration logic...
        SetAsRegistered();
    }

    public static void EnsureAvailable()
    {
        CheckIsRegistered("MySettings is not registered!");
    }
}
```

## Entity Schema

`ApplicationUserRole` links a user, a role and an application. Each user can refer to an authentication type.

```
┌─────────────┐      ┌─────────────────────────┐      ┌─────────────┐
│ User        │      │ ApplicationUserRole     │      │ Role        │
├─────────────┤      ├─────────────────────────┤      ├─────────────┤
│ Id          │◄─────┤ UserId (FK)             │      │ Id          │
│ Name        │      │ RoleId (FK)             ├─────►│ Name        │
│ Email       │      │ ApplicationId (FK)      │      │ Description │
│ Password    │      └─────────────────────────┘      └─────────────┘
│ AuthTypeId  │               │
└─────────────┘               │
       │                      ▼
       │              ┌─────────────┐
       │              │ Application │
       │              ├─────────────┤
       │              │ Id          │
       ▼              │ Name        │
┌─────────────────┐  │ Ip/Port     │
│ AuthenticationType│  │ TicketExp   │
├─────────────────┤  └─────────────┘
│ Id              │
│ Name            │
└─────────────────┘
```

## Configuration Examples

### appsettings.json with Encrypted Values

Chd.Common does not decrypt configuration automatically. Store encrypted text as strings and decrypt each value in your application.

```json
{
  "Database": {
    "ConnectionString": "eJw7sT4xMjEyNDAxMTAxMjEyNDAxMjEyNDAxMjEyNDAxMjEy..."
  },
  "EmailSettings": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "noreply@example.com",
    "Password": "eJw7sT4xMjEyNDAxMjEyNDAxMjEyNDAxMjEyNDAxMjEyNDAx..."
  },
  "JwtSettings": {
    "SecretKey": "eJw7sT4xMjEyNDAxMjEyNDAxMjEyNDAxMjEyNDAxMjEyNDAx...",
    "Issuer": "MyApp",
    "Audience": "MyAppUsers",
    "ExpirationMinutes": 60
  }
}
```

Encryption script:

```csharp
using Microsoft.EntityFrameworkCore;

// Encrypt sensitive values before deployment
string connectionString = "Server=localhost;Database=MyApp;...";
using var crypto = new Cryptography(Environment.GetEnvironmentVariable("ENCRYPTION_KEY")!);
string encrypted = crypto.EncryptV2(connectionString);
Console.WriteLine(encrypted);  // Copy to appsettings.json

// Decrypt at runtime
string decrypted = crypto.Decrypt(encrypted);
var options = new DbContextOptionsBuilder<Chd.Common.Entities.ServiceAuthorizationDBContext>()
    .UseSqlServer(decrypted)
    .Options;
```

## ❓ FAQ

### Why use Chd.Common instead of writing my own utils?
- Time Savings: 10-20 hours of boilerplate per project
- Production use: Used in 18+ production CHD libraries
- Security: Encryption (AES-256 with PBKDF2)
- Updates: Get bug fixes and improvements via NuGet updates
- Consistency: Same APIs across all your projects

### Is the encryption secure enough for production?

The default encryption is kept for compatibility with existing data. For new data on .NET 8 and later, use `EncryptV2()`.

- Default encryption uses AES-256 and PBKDF2 with 2000 iterations and SHA1.
- ⚠️ Default encryption uses a fixed salt and a fixed IV for each key.
- `EncryptV2()` uses AES-GCM, PBKDF2-SHA256 with 600,000 iterations and a random nonce per message. Its salt is also fixed.

`Cryptography` does not accept a custom salt or iteration count. If you need different settings, use the .NET cryptography APIs directly. The following code only derives a key; it does not change how `Cryptography` works.

```csharp
using System.Security.Cryptography;
using System.Text;

var saltBytes = Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("CRYPTO_SALT")!);
using var pdb = new Rfc2898DeriveBytes(key, saltBytes, 10000, HashAlgorithmName.SHA256);
```

### Do I need all the entities (User/Role/Application)?
No. You can:
- Use only the entities you need
- Inherit `DbContext` (not `ServiceAuthorizationDBContext`) and cherry-pick entities
- Create your own entities and use Chd.Common only for utilities

### How do I migrate existing User/Role tables?

Override `OnModelCreating()` in a derived context and change the table and column mappings after calling the base method.

```csharp
using Chd.Common.Entities;
using Microsoft.EntityFrameworkCore;

// Map your existing columns to Chd.Common entities
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Map to existing table
    modelBuilder.Entity<User>(entity =>
    {
        entity.ToTable("tbl_users");  // Your existing table
        entity.Property(e => e.Name).HasColumnName("full_name");
        entity.Property(e => e.Password).HasColumnName("password_hash");
    });
}
```

### Can I use System.Text.Json instead of Newtonsoft.Json for `ToObject()`?
`ToObject<T>()` uses Newtonsoft.Json. For System.Text.Json, call its deserializer directly:

```csharp
using System.Text.Json;

var obj = JsonSerializer.Deserialize<T>(jsonString);
```

### Is `ParseAsStrings()` safe for untrusted input?
Partially:
- ✅ No SQL injection (doesn't touch database)
- ✅ No code execution (pure string manipulation)
- ⚠️ DOS Risk: Complex rules on huge strings can cause performance issues
- ⚠️ XSS Risk: Always HTML-encode parsed values before rendering

Before parsing, limit the input size, and encode the result if you render it as HTML:

```csharp
using System.Text.Encodings.Web;

// Validate input size

if (untrustedHtml.Length > 1_000_000)
    throw new InvalidOperationException("Input too large");

var parsed = untrustedHtml.ParseAsStrings(rules);

// Encode before rendering
string safe = HtmlEncoder.Default.Encode(parsed["content"]);
```

### Which .NET versions are supported?
A single Chd.Common package covers all of these:
- .NET 10
- .NET 8
- .NET Standard 2.0 (AES-GCM encryption, the JSON converters, ASP.NET Core helpers and the database context need .NET 8 or later)

Check [Releases](https://github.com/mehmet-yoldas/Chd.Tutorials) for breaking changes.

### Why is `GetClientIPAddress()` returning null?
Common causes:
- Localhost testing: May return `::1` (IPv6 loopback)
- Missing headers: Load balancer not forwarding `X-Forwarded-For`
- VPN/Proxy: Client IP masked by proxy

If the result is empty, use a fallback value before displaying it:

```csharp
string ip = NetworkUtils.GetClientIPAddress(HttpContext);
if (string.IsNullOrEmpty(ip))
{
    // The method already checks the connection when the header is missing
    ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
}
```

## Troubleshooting

### Issue: `TimeOnly` is serialized in an unexpected format

Cause: the serializer does not have the Chd.Common converter. On .NET 8 and .NET 10, System.Text.Json already writes both `DateOnly` and `TimeOnly` as strings. Chd.Common changes the `TimeOnly` output to `HH:mm:ss.fffffff`.

Fix: register the converters. The order relative to `AddControllers()` does not matter.

```csharp
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddControllers();
builder.Services.AddDateOnlyTimeOnlyStringConverters();
```

If your code creates its own `System.Text.Json.JsonSerializerOptions`, add `DateOnlyTimeOnly.AspNet.Converters.TimeOnlyJsonConverter` to that instance's `Converters` list.

### Issue: `ToMd5()` returns different hash than online tools

Cause: Chd.Common returns uppercase hexadecimal, while some tools use lowercase. Chd.Common also uses ASCII encoding; most tools use UTF-8. For ASCII text, only the letter case differs.

Convert the result to lowercase to compare it with those tools:

```csharp
string hash = "test".ToMd5().ToLower();  // Match lowercase tools
```

### Issue: Decryption fails with "Padding is invalid and cannot be removed"

Cause:
- Wrong decryption key
- Ciphertext corrupted, for example when `+` characters in a URL are changed to spaces

Chd.Common already changes spaces back to `+` before decrypting, so pass the ciphertext directly with the same key used for encryption:

```csharp
using var crypto = new Cryptography(key);
string decrypted = crypto.Decrypt(encrypted);
```

### Issue: `GetEnvirementVariables<T>()` prints error but doesn't throw

Cause: Design choice - prints missing config to console instead of crashing

Throw an exception yourself if the application cannot start without the section:

```csharp
var settings = config.GetEnvirementVariables<EmailSettings>();
if (settings == null)
{
    throw new InvalidOperationException("EmailSettings missing in appsettings.json");
}
```

## Performance Benchmarks

| Operation | Without Chd.Common | With Chd.Common | Speedup |
|-----------|-------------------|-----------------|---------|
| DateOnly JSON Serialization | Manual converter (50 lines) | `.AddDateOnlyTimeOnlyStringConverters()` | 50x less code |
| String Encryption (AES) | Manual AES setup | `.Encrypt(key)` | 30x less code |
| Configuration Loading | Manual try-catch | `.GetEnvirementVariables<T>()` | 10x less code |
| Client IP Detection | Manual header parsing | `GetClientIPAddress()` | 20x less code |
| Enum Description | Reflection boilerplate | `.GetDescription()` | 15x less code |

Memory Usage:
- Cryptography class: ~8 KB per instance (reusable)
- Extension methods: Zero overhead (static)
- Entity Framework entities: Standard EF Core overhead

## Best Practices

1. ✅ Call `AddDateOnlyTimeOnlyStringConverters()` in `Program.cs`.
2. ✅ Encrypt sensitive config values before deployment
3. ✅ Dispose `Cryptography` instances after use
4. ✅ Validate `GetClientIPAddress()` result (can be null)
5. ✅ Use strongly-typed config with `GetEnvirementVariables<T>()`
6. ✅ Add enum descriptions for user-facing text
7. ⚠️ Don't parse untrusted HTML without validation
8. ⚠️ Don't use MD5 for passwords (use ASP.NET Core Identity instead)

## Package Dependencies

| Package | .NET 10 | .NET 8 | .NET Standard 2.0 | Purpose |
|---------|---------|--------|-------------------|---------|
| Microsoft.AspNetCore.App (framework) | ✅ | ✅ | - | HTTP context, IP detection |
| Microsoft.EntityFrameworkCore | 10.0.11 | 8.0.11 | - | Entity Framework Core runtime |
| Microsoft.EntityFrameworkCore.Relational | 10.0.11 | 8.0.11 | - | Relational database provider support |
| Microsoft.Extensions.Configuration | 10.0.11 | 8.0.0 | 6.0.0 | Configuration abstractions |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 10.0.11 | 8.0.0 | 6.0.0 | Environment variable support |
| Microsoft.Extensions.Configuration.Binder | - | - | 6.0.0 | Bind configuration sections |
| Microsoft.Extensions.Configuration.FileExtensions | - | - | 6.0.0 | Read configuration files |
| Microsoft.Extensions.Configuration.Json | - | - | 6.0.0 | Read JSON configuration |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.11 | 8.0.1 | 6.0.0 | Hosting abstractions |
| Newtonsoft.Json | 13.0.4 | 13.0.4 | 13.0.1 | JSON serialization (ToObject) |
| Swashbuckle.AspNetCore.SwaggerGen | 10.2.3 | 6.9.0 | - | Swagger generation support |
| System.Text.Json | - | - | 6.0.10 | System.Text.Json support |

## Contributing

Found a bug? Have a feature request?

1. Issues: [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues)
2. Pull Requests: [GitHub PRs](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls)
3. Discussions: [GitHub Discussions](https://github.com/mehmet-yoldas/Chd.Tutorials)

## 📄 License

This package is free and open-source under the MIT License.

## 🔗 Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-----------|
| Chd.Min.IO | MinIO/S3 object storage with auto image optimization | [NuGet](https://www.nuget.org/packages/Chd.Min.IO) |
| Chd.Common | Infrastructure primitives (this package) | [NuGet](https://www.nuget.org/packages/Chd.Common) |
| All CHD packages | Full list of packages | [NuGet profile](https://www.nuget.org/profiles/mehmetyoldas) |

## Support

If Chd.Common saves you time, consider:
- Star the repo on [GitHub](https://github.com/mehmet-yoldas/Chd.Tutorials)
- Share with your team
- Report bugs to help us improve
- Join discussions for feature requests

## ✍️ Authors

- **Mehmet Yoldaş** ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

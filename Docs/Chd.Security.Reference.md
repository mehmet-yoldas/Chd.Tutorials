# Chd.Security Reference

Detailed reference for [Chd.Security](https://www.nuget.org/packages/Chd.Security/). The package README covers installation, setup and one example of each feature.

## Contents

- [About](#about)
- [Why Chd.Security](#why-chdsecurity)
- [Installation](#installation)
- [JWT Authentication (Symmetric)](#jwt-authentication-symmetric)
- [JWT Authentication (Asymmetric - RSA)](#jwt-authentication-asymmetric---rsa)
- [Cookie Authentication](#cookie-authentication)
- [IP Whitelisting Middleware](#ip-whitelisting-middleware)
- [Secure Login with SecurityContext](#secure-login-with-securitycontext)
- [Configuration Reference](#configuration-reference)
- [Tutorials](#tutorials)
- [API Reference](#api-reference)
- [Security Best Practices](#security-best-practices)
- [Troubleshooting](#troubleshooting)
- [FAQ](#faq)
- [Related CHD Packages](#-related-chd-packages)
- [Contributing](#contributing)
- [Changelog](#changelog)
- [Authors](#-authors)
- [License](#-license)

## About

Chd.Security provides authentication and authorization for .NET 10 applications: JWT tokens, cookie authentication, IP filtering middleware and user login. The .NET Standard 2.0 build contains the JWT token helpers, without the ASP.NET Core middleware and extensions.

### Features

- JWT authentication with symmetric or asymmetric token validation and a configurable token lifetime
- Cookie authentication for MVC apps
- Middleware that restricts access by IP address
- `SecurityContext` for login workflows
- Token services that generate and validate JWTs
- Integration with the ASP.NET Core authentication pipeline

It can be used for web APIs and MVC apps, for microservices that validate tokens issued by one service, and for internal tools or admin panels that restrict access by IP address.

## Why Chd.Security

Chd.Security registers JWT authentication and the token service in one call.

### The problem

Without Chd.Security, each application configures JWT validation itself. Below is the manual setup for symmetric tokens; session handling, token generation and cookie authentication would need separate configuration.

```csharp
// JWT setup without Chd.Security:
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
// ... plus session config, token service, cookie setup, IP filtering...
```

### The solution

These calls show the three main setup and login options. Choose either JWT or cookie authentication for the application. The login call sends the credentials to the token service specified by `Jwt:Issuer`.

```csharp
// One line for JWT auth
builder.Services.UseJwtTokenAuthorization(builder.Configuration);

// Or one line for Cookie auth
var app = builder.UseCookieAuthorization();

// Login through an external token service, from a controller
var token = await SecurityContext.Login(this, userModel);
if (!string.IsNullOrEmpty(token)) return RedirectToAction("Dashboard");
```

### Comparison

| Problem | Without Chd.Security | With Chd.Security |
|---------|---------------------|-------------------|
| JWT setup | JWT configuration written per project | `UseJwtTokenAuthorization()` |
| Cookie authentication | Manual claims and cookie lifetime setup | `UseCookieAuthorization()` |
| IP whitelisting | Custom middleware and header parsing | Built-in middleware and configuration |
| Token generation | Manual JWT creation, signing and validation | `ITokenService` with symmetric and asymmetric support |
| Login | Custom authentication logic | `SecurityContext.Login()` |
| Token renewal | Manual expiration handling | New token issued with `ITokenService.BuildToken()` |

The package integrates with the ASP.NET Core authentication pipeline and supports symmetric JWT, asymmetric JWT and cookie authentication. It is used by the CHD projects.

## Installation

Install the package with one of the commands below, or add the package reference directly to the project file. The .NET 10 build contains all features; the .NET Standard 2.0 build contains only the JWT token helpers.

```bash
dotnet add package Chd.Security --version 10.1.7
```

NuGet Package Manager:

```powershell
Install-Package Chd.Security
```

Package Reference (.csproj):

```xml
<PackageReference Include="Chd.Security" Version="10.1.7" />
```

## JWT Authentication (Symmetric)

Add the `Jwt` section to `appsettings.json`:

```json
// appsettings.json
{
  "Jwt": {
    "Key": "YOUR_256_BIT_SECRET_KEY_MINIMUM_32_CHARACTERS_LONG!!",
    "Issuer": "https://your-auth-server.com",
    "Audience": "your-api-audience",
    "Mode": "Symmetric"
  }
}
```

Register authentication in `Program.cs`. `UseJwtTokenAuthorization` is an extension in the global namespace, so it needs no additional using directive.

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// One line JWT setup
builder.Services.UseJwtTokenAuthorization(builder.Configuration);

builder.Services.AddControllers();
var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

Protect endpoints with `[Authorize]` from `Microsoft.AspNetCore.Authorization`:

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize] // Requires valid JWT token
public class ProductsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetProducts()
    {
        return Ok(new { Message = "Secure data!" });
    }

    [HttpGet("public")]
    [AllowAnonymous] // Public endpoint
    public IActionResult GetPublicData()
    {
        return Ok(new { Message = "No auth needed" });
    }
}
```

## JWT Authentication (Asymmetric - RSA)

RSA is useful for microservices and distributed systems.

### Why use RSA?

| Problem with Symmetric | Asymmetric Solution |
|------------------------|---------------------|
| Same key signs & validates | Private key signs, public key validates |
| Key must be shared with all services | Only auth server has private key |
| One compromised service = system-wide breach | Compromised API can't forge tokens |
| Every service can both sign and validate | Distributed validation, centralized generation |
| Third parties need the secret to validate | Public key can be shared safely |

### When to use RSA

| Scenario | Recommendation | Reason |
|----------|---------------|--------|
| Single monolithic app | Symmetric | Simpler, faster |
| Microservices (3+ APIs) | ✅ Asymmetric | Security isolation |
| Auth server + multiple services | ✅ Asymmetric | Private key stays on auth server |
| Third-party API integration | ✅ Asymmetric | Can share public key safely |
| High-security requirements | ✅ Asymmetric | No shared secrets |
| Public-facing APIs | ✅ Asymmetric | Industry standard |

### Setup

#### Generate an RSA key pair

Run this once. The method writes a 2048-bit key pair and creates the directories if they do not exist. It overwrites existing files at the given paths.

```csharp
using Chd.Security.Services;

TokenService.GenerateRsaKeys(
    privateKeyPath: "Keys/private_key.xml",
    publicKeyPath: "Keys/public_key.xml"
);
// Store private key securely (Azure Key Vault, AWS Secrets Manager)
// Public key can be shared with all services
```

#### Auth server configuration

The auth server needs both keys: the private key to sign tokens and the public key to validate them.

```json
// appsettings.json (Auth Server only)
{
  "Jwt": {
    "Mode": "Asymmetric",
    "PrivateKeyPath": "Keys/private_key.xml",
    "PublicKeyPath": "Keys/public_key.xml",
    "Issuer": "https://auth-server.com",
    "Audience": "all-services"
  }
}
```

#### API services configuration

Services that only validate tokens get the public key.

```json
// appsettings.json (Catalog API, Orders API, Inventory API)
{
  "Jwt": {
    "Mode": "Asymmetric",
    "PublicKeyPath": "Keys/public_key.xml",
    "Issuer": "https://auth-server.com",
    "Audience": "all-services"
  }
}
```

#### Enable RSA authentication

Both the auth server and the API services use the same registration call. `Jwt:Mode` selects RSA, and the middleware loads the public key from `Jwt:PublicKeyPath` when the application starts.

```csharp
// Program.cs (both Auth Server and API Services)
var builder = WebApplication.CreateBuilder(args);

// Asymmetric JWT authentication
builder.Services.UseJwtTokenAuthorization(builder.Configuration);

builder.Services.AddControllers();
var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

### Architecture for an e-commerce platform

In this layout only the auth server has the private key. The client gets a token at login and sends it to the other services, which validate it independently with the public key.

```
┌─────────────────────────────────────────────────────────────┐
│                     CLIENT (Mobile/Web)                      │
└────────────────────────────┬────────────────────────────────┘
                             │
                             │ 1. Login (username/password)
                             ▼
                ┌────────────────────────────┐
                │      AUTH SERVER           │
                │  (Private Key)             │
                │  - Validates credentials   │
                │  - Signs JWT with RSA      │
                │  - Returns token           │
                └────────────┬───────────────┘
                             │
                             │ 2. JWT Token
                             ▼
                ┌────────────────────────────┐
                │         CLIENT             │
                │  Stores token              │
                └────────────┬───────────────┘
                             │
                             │ 3. API Requests with JWT
           ┌─────────────────┼─────────────────┐
           │                 │                 │
           ▼                 ▼                 ▼
  ┌─────────────┐   ┌─────────────┐   ┌─────────────┐
  │ CATALOG API │   │ ORDERS API  │   │ PAYMENT API │
  │ (Public Key)│   │ (Public Key)│   │ (Public Key)│
  │ Validates   │   │ Validates   │   │ Validates   │
  │ Can't       │   │ Can't       │   │ Can't       │
  │    forge    │   │    forge    │   │    forge    │
  └─────────────┘   └─────────────┘   └─────────────┘
```

### Code

Auth server, generating tokens with the private key:

```csharp
// Controllers/AuthController.cs (Auth Server)
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;
    private readonly UserService _userService;

    public AuthController(ITokenService tokenService, UserService userService)
    {
        _tokenService = tokenService;
        _userService = userService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login([FromBody] UserModel model)
    {
        // Validate credentials
        var user = _userService.ValidateUser(model.UserName, model.Password);
        if (user == null)
            return Unauthorized(new { Message = "Invalid credentials" });

        // Generate JWT using RSA private key
        var token = _tokenService.BuildToken(new UserDTO
        {
            Id = user.Id,
            UserName = user.Username,
            Roles = new List<string> { user.Role }
        }, TimeSpan.FromHours(1));

        return Ok(new
        {
            Token = token,
            ExpiresIn = 3600, // 1 hour
            TokenType = "Bearer"
        });
    }
}
```

Catalog API, validating tokens with the public key:

```csharp
// Controllers/ProductsController.cs (Catalog API)
[ApiController]
[Route("api/[controller]")]
[Authorize] // Validates token with public key (can't forge tokens)
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet("{id}")]
    public IActionResult GetProduct(int id)
    {
        // Token validated by middleware using public key
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;
        var role = User.FindFirst(ClaimTypes.Role)?.Value;

        var product = _productService.GetProduct(id);
        return Ok(product);
    }
}
```

Orders API, validating with the same public key:

```csharp
// Controllers/OrdersController.cs (Orders API)
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    [HttpPost]
    public IActionResult CreateOrder([FromBody] OrderRequest request)
    {
        // Same token works across all services
        // Each service validates independently with public key
        // Compromised service can't create fake tokens

        var userName = User.FindFirst(ClaimTypes.Name)?.Value;

        // Create order logic...
        return Ok(new { OrderId = 12345 });
    }
}
```

### Symmetric and asymmetric JWT compared

| Aspect | Symmetric (Shared Secret) | Asymmetric (RSA) |
|--------|--------------------------|------------------|
| Key Distribution | All services need secret key | Only public key distributed |
| Breach Impact | One compromised service = all tokens can be forged | Compromised service can't forge tokens |
| Key Rotation | Update all services simultaneously | Update auth server, distribute the new public key and restart the services |
| Third-Party Access | Can't share key safely | Can share public key with partners |
| Key exposure | A leaked key lets the holder sign tokens | A shared public key only lets the holder validate tokens |

### RSA recommendations

1. Store the private key securely and do not commit it to source control. Chd.Security reads both RSA keys from files. If the key is kept in Azure Key Vault or an environment variable, write it to a protected file and set `Jwt:PrivateKeyPath` to that file.

   ```csharp
   // Read the private key from an environment variable
   var privateKey = Environment.GetEnvironmentVariable("JWT_PRIVATE_KEY");

   // Or from Azure Key Vault (secretClient is an Azure.Security.KeyVault.Secrets.SecretClient)
   var secret = await secretClient.GetSecretAsync("jwt-private-key");
   privateKey = secret.Value.Value;
   ```

2. Rotate keys regularly, for example every 90 days. Generate a new pair, update the configured paths and restart the auth server and the API services.

   ```csharp
   TokenService.GenerateRsaKeys(
       "Keys/private_key_v2.xml",
       "Keys/public_key_v2.xml"
   );
   ```

   Chd.Security accepts one RSA public key per service. There is no `Jwt:Keys` setting and no support for validating several RSA keys at once. Tokens signed with the old key stop validating after the change, so plan rotation around the token lifetime.

3. `TokenService.GenerateRsaKeys` always generates 2048-bit keys and has no key-size parameter. For a larger key, such as 4096 bits, generate the RSAKeyValue XML files yourself and point the configuration to them.

### Performance

| Operation | Symmetric (HS256) | Asymmetric (RS256) |
|-----------|-------------------|-------------------|
| Token Generation | ~0.1 ms | ~2 ms |
| Token Validation | ~0.1 ms | ~0.5 ms |
| Verdict | Faster | Slightly slower, but negligible in most apps |

These figures are approximate and are not a benchmark of this package. RSA generation is slower, but in most applications the difference is small. Use RSA for microservices when the API services should not be able to sign tokens.

## Cookie Authentication

Cookie authentication suits MVC apps that render pages on the server.

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Builds the application and adds the authentication middleware
var app = builder.UseCookieAuthorization();

app.MapControllers();
app.Run();
```

`UseCookieAuthorization()` registers `ITokenService`, builds the application, adds cookie policy, authentication and authorization middleware, and maps the default controller route. Register services before calling it, and do not call `builder.Build()` afterwards.

Cookie authentication needs no configuration section. If you also issue tokens with `ITokenService`, add the `Jwt` section:

```json
{
  "Jwt": {
    "Issuer": "https://your-app.com",
    "Audience": "your-app-users",
    "Key": "YOUR_SECRET_KEY"
  }
}
```

The first argument of `SecurityContext.LoginCookieAuthentitation` is an MVC `Controller`. A Razor Pages `PageModel` cannot be passed directly; Razor Pages apps can post the login to an MVC controller.

```csharp
// Controllers/AccountController.cs
using Chd.Security;
using Chd.Security.DTOs;
using Chd.Security.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
    private readonly ShopDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;

    public AccountController(ShopDbContext db, IPasswordHasher<AppUser> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login() => View();

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string username, string password)
    {
        var userModel = new UserModel
        {
            UserName = username,
            Password = password,
            ApplicationName = "shop"
        };

        bool success = await SecurityContext.LoginCookieAuthentitation(
            this,
            userModel,
            ValidateUser // Your validation function
        );

        if (success)
            return RedirectToAction("Index", "Dashboard");
        else
            return View(); // Show error
    }

    private UserDTO ValidateUser(UserModel model)
    {
        var user = _db.Users.FirstOrDefault(u => u.Username == model.UserName);

        if (user == null) return null!;

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password!);
        if (result == PasswordVerificationResult.Failed) return null!;

        return new UserDTO
        {
            Id = user.Id,
            UserName = user.Username,
            Roles = new List<string> { user.Role }
        };
    }
}
```

Register the hasher with `builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();`.

`LoginCookieAuthentitation` returns `false` when the user name or password is empty, or when the validation function returns `null`. Otherwise it signs in with the user name as `ClaimTypes.Name` and the non-empty roles from the returned `UserDTO`.

## IP Whitelisting Middleware

Restrict access to specific IP addresses, for example for a VPN, internal tools or admin panels.

```json
// appsettings.json
{
  "AllowedIPs": [
    "192.168.1.100",
    "10.0.0.50",
    "203.0.113.42"
  ]
}
```

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseIPFilter();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

You can also pass addresses directly. These are added to the addresses read from configuration.

```csharp
app.UseIPFilter(new List<string> { "127.0.0.1", "::1" });

// Use the connection IP and ignore X-Forwarded-For.
// The first argument is null to use only the configured addresses.
// Call UseIPFilter once; this line is an alternative to the one above.
// app.UseIPFilter(null, trustForwardedHeaders: false);
```

- Matching is an exact, case-sensitive string comparison. CIDR ranges are not supported.
- By default, the middleware uses the first entry of `X-Forwarded-For` when that header is present, and trims whitespace around it. Otherwise it uses the connection IP. Pass `trustForwardedHeaders: false` to always use the connection IP.
- ⚠️ Anyone who can reach the application directly can send an `X-Forwarded-For` header. Leave the default on only behind a reverse proxy that overwrites this header.
- `TrustForwardedHeaders` is a static setting shared by the whole process. The last call to `UseIPFilter` determines its value.
- Blocked clients receive 403 Forbidden. If the whitelist is empty, every request is blocked.
- The configuration is read from `appsettings.json` in the current working directory, plus the environment-specific file and environment variables. `appsettings.json` must exist.

## Secure Login with SecurityContext

For web APIs that get their tokens from an external token service:

```csharp
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] UserModel userModel)
    {
        var token = await SecurityContext.Login(this, userModel);

        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized(new { Message = "Invalid credentials" });
        }

        // Token is also stored in the session
        return Ok(new { Token = token });
    }
}
```

`builder.Services.UseJwtTokenAuthorization(builder.Configuration)` registers session services but does not add the session middleware. Add `app.UseSession();` before `app.MapControllers()`.

How it works:

1. `SecurityContext.Login()` returns an empty string if the user name or password is empty.
2. It posts `userModel` as JSON to the URL in `Jwt:Issuer`. In this setup, `Jwt:Issuer` must be the full URL of the token endpoint.
3. The token service validates the user and returns the raw JWT as the response body.
4. If the response body is `Error`, the method returns an empty string. Otherwise it stores the response body in `HttpContext.Session["Token"]` and returns it.

The method does not check the HTTP status code. An error response with another body, or an empty body, is still stored and returned, so the token service should return `Error` when authentication fails. Use HTTPS, because the request contains the credentials.

### JWT with session tokens

The `WebApplicationBuilder` overload builds the application itself:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization();

var app = builder.UseJwtTokenAuthorization();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

This overload registers the same JWT authentication and sets the session idle timeout to 12 hours. The session cookie is named `.<entry assembly>.Session` and is marked essential. When the session contains a token, the middleware appends it as an `Authorization: Bearer` header. It then adds static files and routing middleware.

## Configuration Reference

### JWT configuration (symmetric)

Add this section to `appsettings.json` when the same secret key signs and validates tokens. All services that exchange these tokens need the same `Key`, `Issuer` and `Audience`.

```json
{
  "Jwt": {
    "Key": "YOUR_MINIMUM_32_CHARACTER_SECRET_KEY",
    "Issuer": "https://your-auth-server.com",
    "Audience": "your-api-name",
    "Mode": "Symmetric"
  }
}
```

| Property | Required | Description |
|----------|----------|-------------|
| `Key` | ✅ Yes | Secret key for signing and validating symmetric tokens. Use a random key of at least 32 bytes |
| `Issuer` | ✅ Yes | Token issuer. Must match the token issuer claim. Also the token endpoint URL used by `SecurityContext.Login()` |
| `Audience` | ✅ Yes | Token audience (your API name) |
| `Mode` | ❌ No | `"Symmetric"` (default) or `"Asymmetric"` |

Only `"Asymmetric"` enables RSA. The comparison ignores case and surrounding whitespace. An omitted value, or any other value, uses symmetric HMAC-SHA256.

### JWT configuration (asymmetric - RSA)

Use this configuration on the service that issues RSA tokens. Services that only validate tokens use the same section without `PrivateKeyPath`. The line after it generates a new key pair; run it once and store the generated files at the configured paths.

```json
{
  "Jwt": {
    "Mode": "Asymmetric",
    "PublicKeyPath": "Keys/public_key.xml",
    "PrivateKeyPath": "Keys/private_key.xml",
    "Issuer": "https://your-auth-server.com",
    "Audience": "your-api-name"
  }
}
```

```csharp
TokenService.GenerateRsaKeys("Keys/private_key.xml", "Keys/public_key.xml");
```

| Property | Required | Description |
|----------|----------|-------------|
| `Mode` | ✅ Yes | `"Asymmetric"` |
| `PublicKeyPath` | ✅ Yes | RSAKeyValue XML file with the public key. Required at startup for every service, including the auth server |
| `PrivateKeyPath` | For issuing tokens | RSAKeyValue XML file with the private key. Read when the service generates a token |
| `Issuer` | ✅ Yes | Token issuer |
| `Audience` | ✅ Yes | Token audience |

Relative key paths are resolved against the current working directory. Keys are cached for the life of the process. `GenerateRsaKeys` clears the `TokenService` cache entries for the paths it writes, but the JWT bearer middleware keeps the public key it loaded at startup. Restart the application after rotating keys.

### Cookie authentication configuration

Cookie authentication needs no configuration section. If you also issue tokens with `ITokenService`, add the `Jwt` section:

```json
{
  "Jwt": {
    "Issuer": "https://your-app.com",
    "Audience": "your-app-users",
    "Key": "YOUR_SECRET_KEY"
  }
}
```

Cookie options:

- Expiration: 20 minutes, sliding
- SameSite: the cookie policy sets the minimum to Strict
- HttpOnly: true (ASP.NET Core default)
- Login path: `/Account/Login` (ASP.NET Core default)
- Access denied path: `/Forbidden/`

### IP Whitelist Configuration

`AllowedIPs` is a top-level array in `appsettings.json`. Each entry must exactly match a client IP address; ranges and CIDR notation are not supported.

```json
{
  "AllowedIPs": [
    "192.168.1.10",
    "10.0.0.50",
    "203.0.113.42"
  ]
}
```

The middleware reads `AllowedIPs` when `UseIPFilter` is called. The whitelist is cached for 20 seconds, but refreshing the cache only reads the in-memory `Chd.Security.AppSettings.AllowedIPs` list again. It does not reread `appsettings.json`. Restart the application to apply changes made to that file.

## Tutorials

### MVC e-commerce with cookie authentication

This MVC shop signs users in with a cookie after checking the email and password in the login controller. The dashboard requires an authenticated user. Anonymous users who open it are redirected to the default login path, `/Account/Login`.

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
var app = builder.UseCookieAuthorization(); // Cookie auth
app.MapControllers();
app.Run();
```

```csharp
// Controllers/LoginController.cs
public class LoginController : Controller
{
    private readonly ShopDbContext _db;

    public LoginController(ShopDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        var userModel = new UserModel
        {
            UserName = email,
            Password = password, // Verified inside the callback
            ApplicationName = "shop"
        };

        // Secure login with cookie
        bool success = await SecurityContext.LoginCookieAuthentitation(
            this,
            userModel,
            user =>
            {
                var dbUser = _db.Users.FirstOrDefault(u =>
                    u.Email == user.UserName);

                if (dbUser == null || !VerifyPassword(dbUser.PasswordHash, user.Password))
                    return null!;

                return new UserDTO
                {
                    Id = dbUser.Id,
                    UserName = dbUser.Email,
                    Roles = new List<string> { dbUser.Role }
                };
            }
        );

        if (success)
            return RedirectToAction("Index", "Dashboard");

        ModelState.AddModelError("", "Invalid email or password");
        return View();
    }

    private bool VerifyPassword(string passwordHash, string? password)
    {
        // Verify with BCrypt, PBKDF2 or ASP.NET Core Identity
        throw new NotImplementedException();
    }
}

// Controllers/DashboardController.cs
[Authorize] // Requires authentication
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        var username = User.Identity?.Name ?? "Guest";
        return View("Index", username);
    }
}
```

### Web API with JWT and IP filtering

JWT authentication applies to protected endpoints throughout the application, while `UseWhen` applies IP filtering only to requests under `/api/admin`. The admin controller requires both a valid token and an allowed client address.

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// JWT authentication
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

// IP filtering for admin routes
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api/admin"),
    appBuilder => appBuilder.UseIPFilter()
);

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

```csharp
// Controllers/AdminController.cs
[ApiController]
[Route("api/admin")]
[Authorize]
public class AdminController : ControllerBase
{
    // Only accessible from whitelisted IPs
    [HttpGet("users")]
    public IActionResult GetUsers()
    {
        return Ok(new { Message = "Admin data" });
    }
}
```

### Microservices with centralized authentication

Auth service, generating tokens:

```csharp
[HttpPost("token")]
public IActionResult GenerateToken([FromBody] UserModel model)
{
    var user = ValidateUser(model); // Returns UserDTO or null
    if (user == null) return Unauthorized();

    var token = _tokenService.BuildToken(user);
    return Ok(new { Token = token });
}
```

Product service, validating tokens:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

```json
// appsettings.json in Product Service
{
  "Jwt": {
    "Issuer": "https://auth-service.com", // Same issuer
    "Audience": "product-service",
    "Key": "SHARED_SECRET_KEY" // Same key
  }
}
```

## API Reference

### Extension methods

`AuthorizationExtensions` and `MiddlewareExtensions` are in the global namespace and are available only in the .NET 10 build.

```csharp
// IServiceCollection: JWT authentication, session services, authorization and ITokenService.
// Jwt:Mode is "Symmetric" (default when omitted) or "Asymmetric".
public static void UseJwtTokenAuthorization(this IServiceCollection builder, IConfiguration configuration);

// WebApplicationBuilder: builds the application and adds JWT authentication that reads the token from the session.
public static WebApplication UseJwtTokenAuthorization(this WebApplicationBuilder builder);

// WebApplicationBuilder: builds the application with cookie authentication.
public static WebApplication UseCookieAuthorization(this WebApplicationBuilder builder);

// IApplicationBuilder: IP filtering. AllowedIps is added to the configured AllowedIPs.
public static IApplicationBuilder UseIPFilter(this IApplicationBuilder builder, List<string>? AllowedIps = null);
public static IApplicationBuilder UseIPFilter(this IApplicationBuilder builder, List<string>? AllowedIps, bool trustForwardedHeaders);
```

`ITokenService` is registered as a scoped service.

### SecurityContext

`Chd.Security.SecurityContext`

```csharp
// JWT login through an external token service
public static Task<string> Login(
    ControllerBase controller,
    UserModel userModel)

// Cookie login with local validation
public static Task<bool> LoginCookieAuthentitation(
    Controller controller,
    UserModel userModel,
    Func<UserModel, UserDTO> func)
```

### ITokenService

`Chd.Security.Interfaces.ITokenService`

```csharp
public interface ITokenService
{
    string BuildToken(UserDTO user, int ticketEpirationSexond = 10);
    string BuildToken(UserDTO user, TimeSpan lifetime); // .NET 10 only, default implementation on the interface
    bool ValidateToken(string token);
}
```

The `int` parameter is a lifetime in minutes, despite its name. The default is 10 minutes.

`Chd.Security.Services.TokenService` implements this interface and takes an `IConfiguration` in its constructor. It can be created directly, including on .NET Standard 2.0:

```csharp
using Chd.Security.Services;

var tokenService = new TokenService(configuration);
var token = tokenService.BuildToken(user, TimeSpan.FromMinutes(15));
bool valid = tokenService.ValidateToken(token);
```

`TokenService.BuildToken(UserDTO user, TimeSpan lifetime)` is available on both target frameworks and uses the exact lifetime. The default implementation on `ITokenService` rounds the lifetime to whole minutes. `TokenService` defines its own `TimeSpan` overload, so calls through the registered service use the exact lifetime.

A generated token contains:

| Claim | Value |
|-------|-------|
| `ClaimTypes.Name` | `UserDTO.UserName`, or `-` if null |
| `ClaimTypes.Actor` | `UserDTO.Actor`, or `-` if null |
| `ClaimTypes.NameIdentifier` | A new random GUID for each token |
| `ClaimTypes.Role` | One claim per entry in `UserDTO.Roles` |

`UserDTO.Id`, `Password`, `ExpirationSecond` and `AuthenticationType` are not written to the token. Identify the user by `ClaimTypes.Name`.

`TokenService.ValidateToken` returns `false` for any validation failure and uses a clock skew of zero. The JWT bearer middleware configured by `UseJwtTokenAuthorization` does not change the default clock skew, which is five minutes. Both check the signature, issuer, audience and lifetime.

### JwtAuthConfig

`Chd.Security.Auth.JwtAuthConfig` is a static helper for symmetric tokens, available on .NET 10 and .NET Standard 2.0. Call `UseJwtAuth` once at startup.

```csharp
public static void UseJwtAuth(string tokenServiceUrl, string issuer, string audience, string key);
public static void UseJwtAuth(IConfiguration configuration);
public static string GetToken(string userName, string password);
public static Task<string> GetTokenAsync(string userName, string password, CancellationToken cancellationToken = default);
public static bool ValidateToken(string token);
```

The `IConfiguration` overload reads `Jwt:ServiceUrl`, `Jwt:Issuer`, `Jwt:Audience` and `Jwt:Key`. `GetTokenAsync` posts `UserName` and `Password` as JSON to the token service and returns the response body. It throws if the response is not successful. `GetToken` is the synchronous version. `ValidateToken` returns `false` for an invalid token.

If required settings are missing, these methods throw `InvalidOperationException`.

### IP address helper

`Chd.Security.Middlewares.IpFilterMiddleware.GetClientIPAddress(HttpContext context)` returns the client IP using the current forwarded-header setting. `GetClientIPAddress(HttpContext context, bool trustForwardedHeaders)` lets you choose.

### Models

`Chd.Security.Models.UserModel`

```csharp
public class UserModel
{
    [Required]
    public string? UserName { get; set; }

    [Required]
    public string? Password { get; set; }

    [Required]
    public string ApplicationName { get; set; }
}
```

`Chd.Security.DTOs.UserDTO`

```csharp
public class UserDTO
{
    public int Id { get; set; }
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? Actor { get; set; }
    public List<string> Roles { get; set; }
    public int? ExpirationSecond { get; set; }
    public AuthenticationType AuthenticationType { get; set; }
}
```

`AuthenticationType` is in the global namespace:

```csharp
public enum AuthenticationType
{
    None,
    LDAP = 1,
    Custom = 2
}
```

## Security Best Practices

1. Use HTTPS only. JWT tokens and login credentials sent over HTTP can be intercepted.
2. Store keys in environment variables or a secret store. Never commit secrets to source control.
3. Rotate keys regularly, for example every 90 days, and restart the services after changing RSA keys.
4. Use asymmetric keys for microservices. Keep the private key on the auth service only.
5. Hash passwords with a salted password-hashing algorithm. Chd.Common provides `ToMd5()` (global namespace), which returns an MD5 hash as a hexadecimal string. MD5 is unsalted and fast to compute, so do not use it for production passwords. Use ASP.NET Core Identity, BCrypt or PBKDF2.
6. Set short token lifetimes, such as 15 to 60 minutes, for sensitive APIs.
7. Implement refresh tokens for long-lived sessions.

## Troubleshooting

### Issue: 401 Unauthorized even with valid token

The issuer or audience does not match, the token has expired, or the signing keys differ.

Check the following validation parameters. `UseJwtTokenAuthorization` sets them from the `Jwt` section.

```csharp
// Check token validation parameters
options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = "YOUR_ISSUER", // Must match token's "iss" claim
    ValidateAudience = true,
    ValidAudience = "YOUR_AUDIENCE", // Must match token's "aud" claim
    ValidateLifetime = true // Checks "exp" claim
};
```

### Issue: IP filtering blocks legitimate users

The proxy or load balancer does not forward the real client IP, the configured address does not exactly match the client address, or the application was not restarted after changing `AllowedIPs`.

`UseIPFilter` reads `X-Forwarded-For` itself by default. If you use ASP.NET Core forwarded headers middleware, put it before the IP filter and restrict it to known proxies. Then disable the IP filter's own header reading so it uses the address determined by that middleware:

```csharp
// Enable X-Forwarded-For header forwarding
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// After forwarded headers middleware
app.UseIPFilter(null, trustForwardedHeaders: false);
```

### Issue: The key is too short

`BuildToken` throws `ArgumentOutOfRangeException` when `Jwt:Key` is too short. Use a random 256-bit key (32 bytes) for HMAC-SHA256:

```json
{
  "Jwt": {
    "Key": "THIS_IS_A_VERY_LONG_SECRET_KEY_AT_LEAST_32_CHARS_123456!"
  }
}
```

## FAQ

### Which authentication should I use?

| Scenario | Recommendation |
|----------|---------------|
| Web API (mobile/SPA clients) | JWT |
| MVC (server-side) | Cookie |
| Microservices | JWT |
| Internal admin tools | Cookie + IP filtering |

### How do I refresh expired tokens?

Chd.Security has no refresh token support. Implement refresh token logic in your own service:

```csharp
[HttpPost("refresh")]
public IActionResult RefreshToken([FromBody] string refreshToken)
{
    var user = ValidateRefreshToken(refreshToken);
    if (user == null) return Unauthorized();

    var newToken = _tokenService.BuildToken(user);
    return Ok(new { Token = newToken });
}
```

### Can I use both JWT and cookie authentication in the same app?

Yes. Configure ASP.NET Core authentication directly to use JWT for API endpoints and cookies for server-rendered pages:

```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { /* JWT config */ })
    .AddCookie(options => { /* Cookie config */ });

// Apply [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
// to API controllers
```

### Is MD5 secure for password hashing?

No. MD5 is deprecated. Use:
- BCrypt (recommended): `BCrypt.Net.HashPassword(password)`
- ASP.NET Core Identity (built-in): Handles hashing + salting automatically

## 🔗 Related CHD Packages

| Package | Description | NuGet |
|---------|-------------|-------|
| Chd.Common | Infrastructure primitives (encryption, configuration, extensions) | [NuGet](https://www.nuget.org/packages/Chd.Common) |
| Chd.Min.IO | MinIO/S3 object storage with image optimization | [NuGet](https://www.nuget.org/packages/Chd.Min.IO) |
| Chd.Logging | Structured logging with Serilog (Graylog, file and console sinks) | [NuGet](https://www.nuget.org/packages/Chd.Logging) |
| Chd.Caching | Redis distributed caching with AOP attributes | [NuGet](https://www.nuget.org/packages/Chd.Caching) |

## Contributing

Found a bug or a security issue? Open an issue in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials/issues).

For feature requests, use [GitHub Issues](https://github.com/mehmet-yoldas/Chd.Tutorials/issues). You can also send changes through [GitHub pull requests](https://github.com/mehmet-yoldas/Chd.Tutorials/pulls).

## Changelog

### 10.1.5

- IP filter forwarded header option: `UseIPFilter` now has an overload accepting `trustForwardedHeaders`. Default stays `true` for backward compatibility. If your app is not behind a trusted reverse proxy, turn it off so clients cannot spoof `X-Forwarded-For`:

```csharp
app.UseIPFilter(allowedIps, trustForwardedHeaders: false);
```

  When `trustForwardedHeaders` is `true`, only the first entry of a comma-separated `X-Forwarded-For` header is used.

- `TokenService.BuildToken` `TimeSpan` overload & null guard: Added `BuildToken(UserDTO user, TimeSpan lifetime)` and guarded against null `user.Roles`. The existing `int` overload keeps its current behavior (minutes) for backward compatibility.

```csharp
var token = tokenService.BuildToken(user, TimeSpan.FromHours(1));
```

- Cookie login roles (behavior change): `SecurityContext.LoginCookieAuthentitation` now assigns the roles from `validUser.Roles` instead of always assigning `"manager"`. Make sure your validation callback populates `UserDTO.Roles`.
- `JwtAuthConfig` & `SecurityContext.Login`: Credentials are now serialized with `System.Text.Json`, HTTP requests reuse a shared `HttpClient`, and `JwtAuthConfig.GetTokenAsync` is available for async callers.

## ✍️ Authors

- Mehmet Yoldaş ([LinkedIn](https://www.linkedin.com/in/mehmet-yoldas/))

See also [contributors on NuGet](https://www.nuget.org/profiles/mehmetyoldas)

## 📄 License

This package is free and open-source under the MIT License.

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

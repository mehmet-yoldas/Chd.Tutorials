using Chd.Identity.Asymmetric.Api.Entities;
using Chd.Migrations.Enums;
using Chd.Security.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("MigratedConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:MigratedConnection is missing.");

await IdentityDatabase.EnsureAsync(connectionString);

// RSA key pair: private.xml signs the tokens (this API only), public.xml validates them (given to the Office API).
// Paths in appsettings.json are relative to the project folder, so no machine-specific path is needed.
var privateKeyPath = Path.GetFullPath(builder.Configuration["Jwt:PrivateKeyPath"]
    ?? throw new InvalidOperationException("Jwt:PrivateKeyPath is missing."), builder.Environment.ContentRootPath);
var publicKeyPath = Path.GetFullPath(builder.Configuration["Jwt:PublicKeyPath"]
    ?? throw new InvalidOperationException("Jwt:PublicKeyPath is missing."), builder.Environment.ContentRootPath);
if (!File.Exists(privateKeyPath) || !File.Exists(publicKeyPath))
{
    TokenService.GenerateRsaKeys(privateKeyPath, publicKeyPath);
    Console.WriteLine($"RSA key pair created: {privateKeyPath} / {publicKeyPath}");
}
builder.Configuration["Jwt:PrivateKeyPath"] = privateKeyPath;
builder.Configuration["Jwt:PublicKeyPath"] = publicKeyPath;

builder.Services.UseJwtTokenAuthorization(builder.Configuration);
builder.Services.AddDbContext<ServiceAuthorizationDBContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "MigratedConnection");
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3365", "http://localhost:3363").AllowAnyHeader().AllowAnyMethod()));

IdentityDatabase.WaitForUserTable(connectionString);

var app = builder.Build();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

using Chd.Identity.Api.Entities;
using Chd.Migrations.Enums;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("MigratedConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:MigratedConnection is missing.");

await IdentityDatabase.EnsureAsync(connectionString);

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

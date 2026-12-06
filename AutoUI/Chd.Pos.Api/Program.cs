using Chd.AutoUI.Extensions;
using Chd.Common.Entities;
using Chd.Migrations.Enums;
using Chd.Pos.Api.Data;
using Chd.Pos.Core.DTOs;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");

await PosDatabaseBootstrap.EnsureAsync(connectionString, builder.Environment.ContentRootPath);

builder.Services.AddDbContext<PosDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5218", "http://localhost:3000", "http://localhost:4000")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
// Add AutoUI services and configure it to scan the assembly containing ProductDto for UI generation and
// use UserRepoesitory.GetUserTokenInfo for user token information.
var app = builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();
Directory.CreateDirectory(@"C:\Temp\logs");
app.UseLogger();
app.UseRedis();
app.MapControllers();

app.Run();

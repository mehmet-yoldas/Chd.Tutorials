using Chd.Purchasing.Data;
using Chd.Purchasing.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PurchasingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Purchasing")));
builder.Services.AddScoped<PurchaseApprovalService>();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3337")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PurchasingDbContext>();
    var approvals = scope.ServiceProvider.GetRequiredService<PurchaseApprovalService>();
    db.Database.EnsureCreated();
    await PurchasingSeed.Ensure(db, approvals);
}

app.UseCors();
app.MapControllers();
app.Run();

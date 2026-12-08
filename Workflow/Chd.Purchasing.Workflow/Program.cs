using Chd.Purchasing.Workflow.Data;
using Chd.Purchasing.Workflow.Migrations;
using Chd.Purchasing.Workflow.Services;
using Chd.Workflow.Extensions;
using FluentMigrator.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("PostgreSQL")
    ?? throw new InvalidOperationException("ConnectionStrings:PostgreSQL is missing.");

await PurchasingDatabase.EnsureAsync(connectionString);

builder.AddWorkflow(options =>
{
    options.DatabaseProvider = "PostgreSQL";
    options.ConnectionString = connectionString;
    options.AutoMigrate = true;
    options.WorkflowDatabaseSchema = "work_flow";
    options.RoutePrefix = "api/workflow";
});

builder.Services.AddDbContext<PurchasingDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<PurchaseApprovalService>();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3339")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PurchasingDbContext>();
    var ready = db.Database
        .SqlQueryRaw<int>("""SELECT COUNT(*)::int AS "Value" FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'PurchaseRequests'""")
        .AsEnumerable()
        .First();
    if (ready == 0)
        db.GetService<IRelationalDatabaseCreator>().CreateTables();
}

await app.UseChdWorkflowAsync();
await PurchasingDatabase.EnsureCurrentColumnsAsync(connectionString);

var migrations = new ServiceCollection()
    .AddFluentMigratorCore()
    .ConfigureRunner(runner => runner
        .AddPostgres()
        .WithGlobalConnectionString(connectionString)
        .ScanIn(typeof(PurchaseWorkflowDefinition).Assembly).For.Migrations())
    .AddLogging(logging => logging.AddFluentMigratorConsole())
    .BuildServiceProvider();
using (var scope = migrations.CreateScope())
    scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PurchasingDbContext>();
    var approvals = scope.ServiceProvider.GetRequiredService<PurchaseApprovalService>();
    await PurchasingSeed.Ensure(db, approvals);
}

app.UseCors();
app.MapControllers();
app.Run();

using Chd.Checkout.Api.Services;
using Chd.Coordination.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3371").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:3334";
});
builder.Services.AddSingleton<CheckoutStore>();

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

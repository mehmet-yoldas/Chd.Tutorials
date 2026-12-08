var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3349").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseMinIO();
app.UseCors();
app.MapControllers();
app.Run();

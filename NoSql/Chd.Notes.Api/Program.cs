var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3351").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddMongoDB();

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

using Chd.Room.Api.Sockets;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3355").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddWebSocketServices<RoomSocket>();

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

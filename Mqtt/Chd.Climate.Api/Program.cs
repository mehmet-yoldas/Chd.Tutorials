using Chd.Climate.Api.Services;
using Chd.MQTT;
using Chd.MQTT.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3359").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddSingleton(ClimateBoard.Shared);
builder.Services.AddMQTTServer<ClimateHandler, MQTTServerServiceBase>(ClimateBoard.Topic);
builder.Services.AddHostedService<RoomSensor>();

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

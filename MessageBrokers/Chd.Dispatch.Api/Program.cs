using Chd.Dispatch.Api.Models;
using Chd.Dispatch.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3353").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer>("orders");
builder.Services.AddMQ();
builder.Services.AddMQProducer<DispatchNote>();
builder.Services.AddHostedService<RabbitConsumers>();

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

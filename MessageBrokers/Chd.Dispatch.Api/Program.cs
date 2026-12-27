using Chd.Dispatch.Api.Models;
using Chd.Dispatch.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:3353").AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddKafkaProducer();
builder.Services.AddKafkaConsumer<OrderKafkaConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterTopic = "orders.dlq";
});

builder.Services.AddMQProducer();
builder.Services.AddMQConsumer<OrderQueueConsumer, DispatchNote>("orders", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "orders.dlq";
});
builder.Services.AddMQConsumer<DefaultQueueConsumer, DispatchNote>("default", opt =>
{
    opt.MaxRetries = 3;
    opt.DeadLetterQueue = "default.dlq";
});

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.Run();

using Chd.Dispatch.Api.Models;
using Chd.MQ;

namespace Chd.Dispatch.Api.Services;

public class OrderQueueConsumer : ConsumerBase<DispatchNote>
{
    public OrderQueueConsumer(RabbitMQ.Client.ConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    protected override string QueueName => "orders";

    public override Task ReceiveAction(DispatchNote? message)
    {
        DispatchInbox.Add("RabbitMQ", "Producer.SendMessage → ReceiveAction", message?.Text ?? "");
        return Task.CompletedTask;
    }
}

public class DefaultQueueConsumer : ConsumerBase<DispatchNote>
{
    public DefaultQueueConsumer(RabbitMQ.Client.ConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    protected override string QueueName => "default";

    public override Task ReceiveAction(DispatchNote? message)
    {
        DispatchInbox.Add("RabbitMQ", "MQUtils.Send → ReceiveAction", message?.Text ?? "");
        return Task.CompletedTask;
    }
}

public class RabbitConsumers : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            OrderQueueConsumer? orders = null;
            DefaultQueueConsumer? defaults = null;
            try
            {
                var factory = MQUtils.GetConnection();
                orders = new OrderQueueConsumer(factory);
                defaults = new DefaultQueueConsumer(factory);
                if (orders.Status && defaults.Status)
                    return;
            }
            catch (Exception exception)
            {
                Console.WriteLine(exception.Message);
            }

            orders?.Dispose();
            defaults?.Dispose();
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}

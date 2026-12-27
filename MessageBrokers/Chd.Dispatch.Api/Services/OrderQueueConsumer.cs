using Chd.Dispatch.Api.Models;
using Chd.MQ;

namespace Chd.Dispatch.Api.Services;

public class OrderQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "IMQProducer.PublishAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}

public class DefaultQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "MQUtils.PublishAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}

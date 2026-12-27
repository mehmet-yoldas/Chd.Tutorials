using Chd.Dispatch.Api.Models;
using Chd.MQ;

namespace Chd.Dispatch.Api.Services;

public class OrderQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "IMQProducer.SendAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}

public class DefaultQueueConsumer : MQConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        DispatchInbox.Add("RabbitMQ", "MQUtils.SendAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}

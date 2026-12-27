using Chd.Dispatch.Api.Models;
using Chd.Kafka;

namespace Chd.Dispatch.Api.Services;

public class OrderKafkaConsumer(ILogger<OrderKafkaConsumer> logger) : KafkaConsumerBase<DispatchNote>
{
    public override Task HandleAsync(DispatchNote message, CancellationToken ct)
    {
        logger.LogInformation("Kafka note received: {Text}", message.Text);
        DispatchInbox.Add("Kafka", "IKafkaProducer.ProduceAsync → HandleAsync", message.Text);
        return Task.CompletedTask;
    }
}

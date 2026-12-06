using Chd.Dispatch.Api.Models;
using Chd.Kafka;
using Confluent.Kafka;
using Newtonsoft.Json;

namespace Chd.Dispatch.Api.Services;

public class OrderKafkaConsumer : ConsumerServiceBase
{
    public override void OnMessageDelivered(string message)
    {
        var note = JsonConvert.DeserializeObject<DispatchNote>(message);
        DispatchInbox.Add("Kafka", "MessageProducer.Produce → OnMessageDelivered", note?.Text ?? message);
    }

    public override void OnErrorOccured(Error error)
    {
    }
}

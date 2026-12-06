using Chd.MQTT;

namespace Chd.Climate.Api.Services;

public sealed class ClimateHandler : MQTTClientServiceBase
{
    public ClimateHandler(string topic) : base(topic)
    {
    }

    protected override Task ApplicationMessageReceivedAsync(string message)
    {
        ClimateBoard.Shared.Accept(message);
        return Task.CompletedTask;
    }
}

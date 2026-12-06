using Chd.MQTT;
using Chd.MQTT.Config;

namespace Chd.Climate.Api.Services;

public static class DevicePublisher
{
    public static async Task SendAsync(MQTTConfig config, string topic, string message)
    {
        using var client = await MQTTUtils.SendMessageAsync(config, topic, message);
    }
}

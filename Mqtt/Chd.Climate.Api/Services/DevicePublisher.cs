using Chd.MQTT.Config;
using MQTTnet;
using MQTTnet.Client;

namespace Chd.Climate.Api.Services;

public static class DevicePublisher
{
    // MQTTUtils.SendMessage returns before the connection is up, so the sensor
    // performs that same connect-and-publish in order and waits for each step.
    public static async Task SendAsync(MQTTConfig config, string topic, string message)
    {
        using var client = new MqttFactory().CreateMqttClient();
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(config.Host, config.Port)
            .WithCredentials(config.UserName, config.Password)
            .WithClientId(Guid.NewGuid().ToString())
            .WithCleanSession()
            .Build();

        var connected = await client.ConnectAsync(options);
        if (connected.ResultCode != MqttClientConnectResultCode.Success)
            throw new InvalidOperationException($"The sensor was refused: {connected.ResultCode}.");

        await client.PublishAsync(new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(message)
            .Build());
    }
}

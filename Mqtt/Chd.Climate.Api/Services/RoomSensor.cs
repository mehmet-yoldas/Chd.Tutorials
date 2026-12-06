using System.Text.Json;
using Chd.MQTT.Config;
using Microsoft.Extensions.Options;

namespace Chd.Climate.Api.Services;

public sealed class RoomSensor(IOptions<MQTTConfig> mqtt) : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(1.5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DevicePublisher.SendAsync(mqtt.Value, ClimateBoard.Topic, NextPayload());
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                ClimateBoard.Shared.Fail(exception.Message);
            }

            var version = ClimateBoard.Shared.IntervalVersion;
            var until = DateTime.UtcNow.AddSeconds(ClimateBoard.Shared.IntervalSeconds);
            while (DateTime.UtcNow < until && ClimateBoard.Shared.IntervalVersion == version)
                await Task.Delay(200, stoppingToken);
        }
    }

    // 30 and 50, each reduced by a random whole number from 0 through 5.
    private static string NextPayload() => JsonSerializer.Serialize(new
    {
        temperature = 30 - Random.Shared.Next(6),
        humidity = 50 - Random.Shared.Next(6),
        sentAt = DateTimeOffset.Now,
    }, Json);
}

using System.Text.Json;
using Chd.Climate.Api.Models;

namespace Chd.Climate.Api.Services;

public sealed class ClimateBoard
{
    public static ClimateBoard Shared { get; } = new();

    public const string Topic = "sensors/room";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly object _gate = new();
    private readonly Queue<Reading> _recent = new();
    private int _intervalSeconds = 5;
    private int _intervalVersion;
    private int _received;
    private string? _lastError;
    private Reading? _latest;

    public int IntervalSeconds
    {
        get { lock (_gate) return _intervalSeconds; }
    }

    public int IntervalVersion
    {
        get { lock (_gate) return _intervalVersion; }
    }

    public void SetInterval(int seconds)
    {
        lock (_gate)
        {
            _intervalSeconds = seconds;
            _intervalVersion++;
        }
    }

    public void Fail(string message)
    {
        lock (_gate)
            _lastError = message;
    }

    public void Accept(string payload)
    {
        var body = JsonSerializer.Deserialize<SensorPayload>(payload, Json);
        var reading = new Reading
        {
            Temperature = body?.Temperature ?? 0,
            Humidity = body?.Humidity ?? 0,
            SentAt = body?.SentAt ?? DateTimeOffset.Now,
            ReceivedAt = DateTimeOffset.Now,
            Payload = payload,
        };

        lock (_gate)
        {
            if (_latest?.Payload == payload && reading.ReceivedAt - _latest.ReceivedAt < TimeSpan.FromSeconds(1))
                return;

            _latest = reading;
            _lastError = null;
            _received++;
            _recent.Enqueue(reading);
            while (_recent.Count > 8)
                _recent.Dequeue();
        }
    }

    public ClimateView View(string broker)
    {
        lock (_gate)
        {
            return new ClimateView(
                _intervalSeconds,
                Topic,
                broker,
                _received,
                _lastError,
                _latest,
                _recent.Reverse().ToList());
        }
    }

    private sealed class SensorPayload
    {
        public int Temperature { get; set; }

        public int Humidity { get; set; }

        public DateTimeOffset SentAt { get; set; }
    }
}

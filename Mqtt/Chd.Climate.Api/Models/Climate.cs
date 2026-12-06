namespace Chd.Climate.Api.Models;

public sealed class Reading
{
    public int Temperature { get; init; }

    public int Humidity { get; init; }

    public DateTimeOffset SentAt { get; init; }

    public DateTimeOffset ReceivedAt { get; init; }

    public string Payload { get; init; } = "";
}

public sealed record ClimateView(
    int IntervalSeconds,
    string Topic,
    string Broker,
    int Received,
    string? LastError,
    Reading? Latest,
    IReadOnlyList<Reading> Recent);

public sealed class IntervalRequest
{
    public int Seconds { get; set; }
}

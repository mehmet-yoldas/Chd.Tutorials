namespace Chd.Dispatch.Api.Models;

public class DispatchNote
{
    public string Text { get; set; } = "";

    public string Bus { get; set; } = "";
}

public class DispatchRequest
{
    public string? Text { get; set; }

    public string? Call { get; set; }
}

public record ReceivedNote(string Bus, string Call, string Text, DateTimeOffset At);

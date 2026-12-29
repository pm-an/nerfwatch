using System.Text.Json.Serialization;

namespace SlackWater.Application.Data;

[JsonConverter(typeof(JsonStringEnumConverter<CallEventKind>))]
public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

public sealed class CallEventEntity
{
    public long Id { get; set; }

    public CallEntity? Call { get; set; }

    public long CallId { get; set; }

    public DateTimeOffset At { get; set; }

    public CallEventKind Kind { get; set; }

    public required string Details { get; set; }
}

public sealed class OutboxMessageEntity
{
    public long Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public CallEventKind Type { get; set; }

    public required string Payload { get; set; }
}

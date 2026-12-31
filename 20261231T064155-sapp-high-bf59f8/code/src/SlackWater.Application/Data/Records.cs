namespace SlackWater.Application.Data;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

public sealed class CallEvent
{
    public long Id { get; private set; }

    public ShipCall? Call { get; init; }

    public DateTimeOffset At { get; init; }

    public CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

public sealed class ClosureEntry
{
    public long Id { get; private set; }

    public Guid PublicId { get; init; }

    public DateTimeOffset From { get; init; }

    public DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

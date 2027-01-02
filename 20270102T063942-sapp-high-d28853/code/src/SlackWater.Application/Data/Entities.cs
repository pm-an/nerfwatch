using SlackWater.Domain;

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

    public int CallId { get; private set; }

    public required ShipCall Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

public sealed class ClosureEntry
{
    public int Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

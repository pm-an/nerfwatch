using SlackWater.Domain;

namespace SlackWater.Application.Common;

public sealed class ClosureRecord
{
    public required Guid PublicId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

public sealed class CallEvent
{
    public long Id { get; private set; }

    public ShipCall? Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset At { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

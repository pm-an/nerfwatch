using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>One line of the append-only history of a call.</summary>
public sealed class CallEvent
{
    public int Id { get; private set; }

    public int CallId { get; private set; }

    public required ShipCall Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

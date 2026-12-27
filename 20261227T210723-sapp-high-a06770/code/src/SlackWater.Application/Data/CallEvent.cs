using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>A line of the history of a call. Rows are only ever added.</summary>
public sealed class CallEvent
{
    public long Id { get; private set; }

    public long CallId { get; private set; }

    public ShipCall? Call { get; init; }

    public DateTimeOffset At { get; init; }

    public CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

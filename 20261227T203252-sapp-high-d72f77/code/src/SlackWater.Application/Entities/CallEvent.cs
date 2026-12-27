using SlackWater.Domain;

namespace SlackWater.Application.Entities;

/// <summary>One line in the history of a call. Only ever added.</summary>
public sealed class CallEvent
{
    public int Id { get; private set; }

    public int CallId { get; private set; }

    public ShipCall? Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

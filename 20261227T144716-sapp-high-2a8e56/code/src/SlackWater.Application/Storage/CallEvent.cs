using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>One line in the history of a call. Only ever added.</summary>
public sealed class CallEvent
{
    public long Id { get; private set; }

    public required ShipCall Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

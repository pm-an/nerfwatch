using SlackWater.Domain.Calls;

namespace SlackWater.Application.Storage;

/// <summary>One line in the history of a call. Rows are only ever added.</summary>
public sealed class CallEvent
{
    public required ShipCall Call { get; init; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

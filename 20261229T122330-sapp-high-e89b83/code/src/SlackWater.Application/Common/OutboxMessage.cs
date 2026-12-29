using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

/// <summary>A change of a call that other systems still have to hear about.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required Guid CallId { get; init; }

    public required int Revision { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }

    public required DateTimeOffset At { get; init; }
}

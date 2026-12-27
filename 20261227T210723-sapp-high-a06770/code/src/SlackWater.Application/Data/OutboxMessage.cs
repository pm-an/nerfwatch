using SlackWater.Domain;

namespace SlackWater.Application.Data;

public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; init; }

    public CallEventKind Kind { get; init; }

    /// <summary>The call after the change, as JSON.</summary>
    public required string Payload { get; init; }
}

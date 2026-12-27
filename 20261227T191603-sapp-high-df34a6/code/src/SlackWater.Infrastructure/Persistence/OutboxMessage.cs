namespace SlackWater.Infrastructure.Persistence;

/// <summary>A change to a call that other systems still have to hear about.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

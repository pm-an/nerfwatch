namespace SlackWater.Infrastructure.Persistence;

/// <summary>A change waiting to be told to the outside world, saved in the same transaction as the change.</summary>
public sealed class OutboxMessage
{
    public int Id { get; private set; }

    public Guid MessageId { get; init; }

    public string Type { get; init; } = string.Empty;

    public string Payload { get; init; } = string.Empty;

    public DateTimeOffset OccurredAt { get; init; }
}

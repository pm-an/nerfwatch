namespace SlackWater.Infrastructure;

internal sealed class OutboxMessage
{
    public long Id { get; init; }

    public required Guid CallId { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string Kind { get; init; }

    public required string Payload { get; init; }
}

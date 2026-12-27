namespace SlackWater.Application.Entities;

public sealed class OutboxMessage
{
    public int Id { get; private set; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

namespace SlackWater.Application.Data;

/// <summary>A change waiting to be told to the outside world.</summary>
public sealed class OutboxMessage
{
    public int Id { get; private set; }

    public required string Type { get; init; }

    public required string Payload { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }
}

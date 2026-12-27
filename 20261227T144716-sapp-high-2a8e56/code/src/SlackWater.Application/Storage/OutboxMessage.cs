namespace SlackWater.Application.Storage;

/// <summary>A message to the outside world, stored together with the change it tells about.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required Guid MessageId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required string Kind { get; init; }

    public required string Payload { get; init; }
}

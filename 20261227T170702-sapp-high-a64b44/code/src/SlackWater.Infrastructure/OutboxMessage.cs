namespace SlackWater.Infrastructure;

/// <summary>News for other systems, saved together with the change that it tells about.</summary>
internal sealed class OutboxMessage
{
    public required Guid MessageId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

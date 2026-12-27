namespace SlackWater.Application.Storage;

/// <summary>A change to a call that waits to be told to other systems.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset At { get; init; }

    public required string Kind { get; init; }

    public required string Payload { get; init; }
}

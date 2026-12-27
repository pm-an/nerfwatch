namespace SlackWater.Application.Harbour;

/// <summary>A change to a call, stored with the change itself so that other systems can be told about it.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset At { get; init; }

    public required string Kind { get; init; }

    public required string Payload { get; init; }
}

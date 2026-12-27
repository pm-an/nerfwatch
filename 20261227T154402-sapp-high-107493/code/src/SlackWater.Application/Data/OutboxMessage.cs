namespace SlackWater.Application.Data;

public sealed class OutboxMessage
{
    public long Id { get; private set; }

    public required DateTimeOffset At { get; init; }

    public required string Type { get; init; }

    public required string Payload { get; init; }
}

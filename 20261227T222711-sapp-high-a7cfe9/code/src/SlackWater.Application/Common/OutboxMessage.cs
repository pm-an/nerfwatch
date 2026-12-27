namespace SlackWater.Application.Common;

/// <summary>A change that still has to be told to the outside world.</summary>
public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(DateTimeOffset occurredAt, string type, string payload)
    {
        OccurredAt = occurredAt;
        Type = type;
        Payload = payload;
    }

    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Type { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;
}

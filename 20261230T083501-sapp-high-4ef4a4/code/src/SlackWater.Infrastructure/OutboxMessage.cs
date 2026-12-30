namespace SlackWater.Infrastructure;

/// <summary>A change to a call, stored to be passed on to other systems.</summary>
internal sealed record OutboxMessage(DateTimeOffset At, string Kind, string Payload);

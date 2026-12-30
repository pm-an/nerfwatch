namespace SlackWater.Domain;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

public sealed record CallEvent(Guid CallId, DateTimeOffset At, CallEventKind Kind, string Details);

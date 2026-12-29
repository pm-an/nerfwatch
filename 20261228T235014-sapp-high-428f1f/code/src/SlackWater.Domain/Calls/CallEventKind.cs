namespace SlackWater.Domain.Calls;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

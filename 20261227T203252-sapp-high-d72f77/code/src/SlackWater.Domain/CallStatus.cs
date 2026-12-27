namespace SlackWater.Domain;

public enum CallStatus
{
    Waiting,
    Planned,
    NeedsReplan,
    Cancelled,
}

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

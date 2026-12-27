namespace SlackWater.Domain;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

/// <summary>One line in the history of a call. It is only ever added.</summary>
public sealed class CallEvent
{
    public long Id { get; private set; }

    public required DateTimeOffset At { get; init; }

    public required CallEventKind Kind { get; init; }

    public required string Details { get; init; }
}

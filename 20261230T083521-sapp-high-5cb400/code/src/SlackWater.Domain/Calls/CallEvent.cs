namespace SlackWater.Domain.Calls;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

/// <summary>One line of a call's history. Never changed once written.</summary>
public sealed class CallEvent
{
    private CallEvent()
    {
    }

    internal CallEvent(ShipCall call, DateTimeOffset at, CallEventKind kind, string details)
    {
        Call = call;
        At = at;
        Kind = kind;
        Details = details;
    }

    public int Id { get; private set; }

    public ShipCall Call { get; private set; } = null!;

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; } = string.Empty;
}

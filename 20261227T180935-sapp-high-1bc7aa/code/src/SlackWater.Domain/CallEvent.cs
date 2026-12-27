namespace SlackWater.Domain;

public enum CallEventKind
{
    Created,
    Planned,
    Replanned,
    ClosureAffected,
    Cancelled,
}

/// <summary>One line in the history of a call. Only a change of the call itself creates one.</summary>
public sealed class CallEvent
{
    private CallEvent()
    {
    }

    internal CallEvent(ShipCall call, CallEventKind kind, string details, DateTimeOffset at)
    {
        Call = call;
        Kind = kind;
        Details = details;
        At = at;
    }

    public long Id { get; private set; }

    public ShipCall Call { get; private set; } = null!;

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; } = "";

    public DateTimeOffset At { get; private set; }
}

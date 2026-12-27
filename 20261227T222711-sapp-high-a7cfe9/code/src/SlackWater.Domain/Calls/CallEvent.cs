namespace SlackWater.Domain.Calls;

/// <summary>One line of the history of a call. Lines are only ever added.</summary>
public sealed class CallEvent
{
    private CallEvent()
    {
    }

    public CallEvent(ShipCall call, DateTimeOffset at, CallEventKind kind, string details)
    {
        Call = call;
        At = at;
        Kind = kind;
        Details = details;
    }

    public long Id { get; private set; }

    public int CallId { get; private set; }

    public ShipCall? Call { get; private set; }

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; } = string.Empty;
}

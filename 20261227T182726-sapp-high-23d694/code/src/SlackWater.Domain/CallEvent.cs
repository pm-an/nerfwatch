namespace SlackWater.Domain;

/// <summary>One line in the history of a ship call. It is written once and never changed.</summary>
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

    public long Id { get; private set; }

    public ShipCall Call { get; private set; } = null!;

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; } = "";
}

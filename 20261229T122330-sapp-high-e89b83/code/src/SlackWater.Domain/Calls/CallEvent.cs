namespace SlackWater.Domain.Calls;

/// <summary>One line in the history of a call. Written with the change it describes and never touched again.</summary>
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

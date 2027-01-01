namespace SlackWater.Domain.Calls;

/// <summary>What happened to a call. Written once and never changed.</summary>
public sealed class CallEvent
{
    internal CallEvent(DateTimeOffset at, CallEventKind kind, string details)
    {
        At = at;
        Kind = kind;
        Details = details;
    }

    public long Id { get; private set; }

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; }
}

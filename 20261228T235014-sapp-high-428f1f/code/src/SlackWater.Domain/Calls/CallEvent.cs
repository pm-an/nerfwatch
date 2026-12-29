namespace SlackWater.Domain.Calls;

/// <summary>One line in the history of a call. It is added once and never changed.</summary>
public sealed class CallEvent
{
    internal CallEvent(Guid callId, DateTimeOffset at, CallEventKind kind, string details)
    {
        CallId = callId;
        At = at;
        Kind = kind;
        Details = details;
    }

    public long Id { get; private set; }

    public Guid CallId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; }
}

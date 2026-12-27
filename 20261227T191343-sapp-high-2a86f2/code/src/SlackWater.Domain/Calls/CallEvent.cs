namespace SlackWater.Domain.Calls;

/// <summary>One line in the history of a call. Events are only ever added.</summary>
public sealed class CallEvent
{
    internal CallEvent(DateTimeOffset at, CallEventKind kind, string details) => (At, Kind, Details) = (at, kind, details);

    public long Id { get; private set; }

    public DateTimeOffset At { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Details { get; private set; }
}

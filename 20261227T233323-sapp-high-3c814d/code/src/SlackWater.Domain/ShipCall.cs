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

/// <summary>A ship call. Every change raises the revision and says what happened.</summary>
public sealed class ShipCall
{
    public required Guid PublicId { get; init; }

    public required string VesselName { get; init; }

    public required decimal Length { get; init; }

    public required decimal Draught { get; init; }

    public required bool NeedsShorePower { get; init; }

    public required DateTimeOffset RequestedArrival { get; init; }

    public required int StayMinutes { get; init; }

    public required int Priority { get; init; }

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    /// <summary>Whether a change asked for by someone who saw this revision may go ahead.</summary>
    public bool AcceptsChangeFrom(int? revision) => revision == Revision && Status != CallStatus.Cancelled;

    public CallEventKind PlanAt(string berthCode, DateTimeOffset arrival)
    {
        EnsureNotCancelled();
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        return Become(CallStatus.Planned, kind);
    }

    /// <summary>The planned berth and time are kept for reference.</summary>
    public CallEventKind AwaitReplan()
    {
        EnsureNotCancelled();
        return Become(CallStatus.NeedsReplan, CallEventKind.ClosureAffected);
    }

    public CallEventKind Cancel()
    {
        EnsureNotCancelled();
        return Become(CallStatus.Cancelled, CallEventKind.Cancelled);
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    private CallEventKind Become(CallStatus status, CallEventKind kind)
    {
        Status = status;
        Revision++;
        return kind;
    }

    private void EnsureNotCancelled()
    {
        if (Status == CallStatus.Cancelled)
        {
            throw new InvalidOperationException("A cancelled call cannot change.");
        }
    }
}

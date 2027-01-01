namespace SlackWater.Domain.Calls;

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

/// <summary>A ship's wish to visit, and where it stands. Every change grows the revision.</summary>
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

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    /// <summary>Whether a change made against this revision may still be applied.</summary>
    public bool AcceptsChangeTo(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    public CallEventKind Plan(string berthCode, DateTimeOffset arrival)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        Revision++;
        return kind;
    }

    /// <summary>The planned berth and time stay for reference, but the call no longer blocks others.</summary>
    public void RequireReplan()
    {
        Status = CallStatus.NeedsReplan;
        Revision++;
    }

    public void Cancel()
    {
        Status = CallStatus.Cancelled;
        Revision++;
    }
}

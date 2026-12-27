namespace SlackWater.Domain;

/// <summary>A ship that asks for the harbour. Every change grows its revision.</summary>
public sealed class ShipCall
{
    public long Id { get; private set; }

    public Guid PublicId { get; init; }

    public required string VesselName { get; init; }

    public decimal Length { get; init; }

    public decimal Draught { get; init; }

    public bool NeedsShorePower { get; init; }

    public DateTimeOffset RequestedArrival { get; init; }

    public int StayMinutes { get; init; }

    public int Priority { get; init; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    /// <summary>Whether a change based on that revision may still be made.</summary>
    public bool AcceptsChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public CallEventKind Plan(string berthCode, DateTimeOffset arrival)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        (PlannedBerth, PlannedArrival) = (berthCode, arrival);
        return Change(CallStatus.Planned, kind);
    }

    /// <summary>The planned berth and time stay for reference, but no longer block others.</summary>
    public CallEventKind RequireReplan() => Change(CallStatus.NeedsReplan, CallEventKind.ClosureAffected);

    public CallEventKind Cancel() => Change(CallStatus.Cancelled, CallEventKind.Cancelled);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    private CallEventKind Change(CallStatus status, CallEventKind kind)
    {
        Status = status;
        Revision++;
        return kind;
    }
}

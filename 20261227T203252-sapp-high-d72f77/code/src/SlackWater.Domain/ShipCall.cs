namespace SlackWater.Domain;

/// <summary>A ship call and the changes it can go through. Every change raises the revision.</summary>
public sealed class ShipCall
{
    public int Id { get; private set; }

    public Guid PublicId { get; private set; } = Guid.NewGuid();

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

    public DateTimeOffset? PlannedDeparture { get; private set; }

    public int Revision { get; private set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>Whether someone who saw the given revision may still change the call.</summary>
    public bool CanChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    /// <summary>Saves the slot. The caller has already checked it against the harbour rules.</summary>
    public CallEventKind Plan(string berthCode, DateTimeOffset arrival)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        PlannedDeparture = arrival + Stay;
        Change(CallStatus.Planned);
        return kind;
    }

    public CallEventKind Cancel()
    {
        Change(CallStatus.Cancelled);
        return CallEventKind.Cancelled;
    }

    /// <summary>A closure hits the plan. Berth and time stay for reference but no longer block others.</summary>
    public CallEventKind NeedReplan()
    {
        Change(CallStatus.NeedsReplan);
        return CallEventKind.ClosureAffected;
    }

    private void Change(CallStatus status)
    {
        Status = status;
        Revision++;
    }
}

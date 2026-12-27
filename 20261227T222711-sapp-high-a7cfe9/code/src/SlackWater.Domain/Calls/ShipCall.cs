namespace SlackWater.Domain.Calls;

/// <summary>A ship call. Every change to it raises its revision.</summary>
public sealed class ShipCall
{
    private ShipCall()
    {
    }

    public int Id { get; private set; }

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; } = string.Empty;

    public decimal Length { get; private set; }

    public decimal Draught { get; private set; }

    public bool NeedsShorePower { get; private set; }

    public DateTimeOffset RequestedArrival { get; private set; }

    public int StayMinutes { get; private set; }

    public int Priority { get; private set; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    /// <summary>Kept beside the arrival so that the database can find the stays of a period.</summary>
    public DateTimeOffset? PlannedDeparture { get; private set; }

    public int Revision { get; private set; }

    public static ShipCall Register(Visit visit, string vesselName, int priority) => new()
    {
        PublicId = visit.CallId,
        VesselName = vesselName,
        Length = visit.VesselLength,
        Draught = visit.Draught,
        NeedsShorePower = visit.NeedsShorePower,
        RequestedArrival = visit.RequestedArrival,
        StayMinutes = (int)visit.Stay.TotalMinutes,
        Priority = priority,
        Status = CallStatus.Waiting,
        Revision = 1,
    };

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>Gives the call a place and says whether it had one before.</summary>
    public CallEventKind Plan(string berthCode, DateTimeOffset arrival)
    {
        var kind = PlannedArrival is null ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        PlannedDeparture = arrival.AddMinutes(StayMinutes);
        Revision++;
        return kind;
    }

    public void Cancel()
    {
        Status = CallStatus.Cancelled;
        Revision++;
    }

    /// <summary>The berth and time stay for reference but no longer block others.</summary>
    public void RequireReplan()
    {
        Status = CallStatus.NeedsReplan;
        Revision++;
    }
}

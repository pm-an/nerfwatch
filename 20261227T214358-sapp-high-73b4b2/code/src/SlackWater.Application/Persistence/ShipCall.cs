using SlackWater.Domain;

namespace SlackWater.Application.Persistence;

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

public sealed class ShipCall
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public required string VesselName { get; set; }

    public decimal Length { get; set; }

    public decimal Draught { get; set; }

    public bool NeedsShorePower { get; set; }

    public DateTimeOffset RequestedArrival { get; set; }

    public int StayMinutes { get; set; }

    public int Priority { get; set; }

    public CallStatus Status { get; set; }

    public string? PlannedBerth { get; set; }

    public DateTimeOffset? PlannedArrival { get; set; }

    public int Revision { get; set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>Whether a change made by someone who saw this revision may go ahead.</summary>
    public bool AcceptsChange(int expectedRevision) => Revision == expectedRevision && Status != CallStatus.Cancelled;

    /// <returns>Whether the call had a plan before.</returns>
    public bool Plan(string berth, DateTimeOffset arrival)
    {
        var hadPlan = PlannedArrival is not null;
        Status = CallStatus.Planned;
        PlannedBerth = berth;
        PlannedArrival = arrival;
        Revision++;
        return hadPlan;
    }

    /// <summary>Keeps the planned berth and time for reference; they no longer block others.</summary>
    public void RequireNewPlan()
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

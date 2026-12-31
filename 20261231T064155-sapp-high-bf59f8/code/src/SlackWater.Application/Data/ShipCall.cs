using SlackWater.Domain;

namespace SlackWater.Application.Data;

public enum CallStatus
{
    Waiting,
    Planned,
    NeedsReplan,
    Cancelled,
}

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

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    /// <summary>Kept for reference when the call has to be planned again or is cancelled.</summary>
    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    public ICollection<CallEvent> Events { get; } = [];

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>Gives the call its place and says what kind of event that was.</summary>
    public CallEventKind PlanAt(string berth, DateTimeOffset arrival)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        (PlannedBerth, PlannedArrival, Status) = (berth, arrival, CallStatus.Planned);
        Revision++;
        return kind;
    }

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

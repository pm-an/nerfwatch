namespace SlackWater.Domain;

public enum CallStatus
{
    Waiting,
    Planned,
    NeedsReplan,
    Cancelled,
}

/// <summary>A ship that wants to come in, and what has been planned for it so far.</summary>
public sealed class ShipCall
{
    /// <summary>The key in storage. It never leaves the system; <see cref="PublicId"/> does.</summary>
    public int Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required string VesselName { get; init; }

    public required decimal Length { get; init; }

    public required decimal Draught { get; init; }

    public required bool NeedsShorePower { get; init; }

    public required DateTimeOffset RequestedArrival { get; init; }

    public required TimeSpan Stay { get; init; }

    public required int Priority { get; init; }

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    /// <summary>Kept for reference when a closure means the call has to be planned again.</summary>
    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <returns>Whether the call had been planned before.</returns>
    public bool Plan(string berthCode, DateTimeOffset arrival)
    {
        var planAgain = Status != CallStatus.Waiting;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        Revision++;
        return planAgain;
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

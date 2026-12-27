using SlackWater.Domain.Planning;

namespace SlackWater.Domain.Calls;

/// <summary>A ship that wants to visit. Every change raises the revision.</summary>
public sealed class ShipCall(
    Guid publicId,
    string vesselName,
    decimal length,
    decimal draught,
    bool needsShorePower,
    DateTimeOffset requestedArrival,
    int stayMinutes,
    int priority)
{
    public long Id { get; private set; }

    public Guid PublicId { get; private set; } = publicId;

    public string VesselName { get; private set; } = vesselName;

    public decimal Length { get; private set; } = length;

    public decimal Draught { get; private set; } = draught;

    public bool NeedsShorePower { get; private set; } = needsShorePower;

    public DateTimeOffset RequestedArrival { get; private set; } = requestedArrival;

    public int StayMinutes { get; private set; } = stayMinutes;

    public int Priority { get; private set; } = priority;

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>True when the caller saw the latest revision of a call that can still change.</summary>
    public bool CanChangeFrom(int expectedRevision) =>
        Status != CallStatus.Cancelled && Revision == expectedRevision;

    public CallEventKind Plan(string berthCode, DateTimeOffset arrival)
    {
        EnsureNotCancelled();
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        Revision++;
        return kind;
    }

    public void Cancel()
    {
        EnsureNotCancelled();
        Status = CallStatus.Cancelled;
        PlannedBerth = null;
        PlannedArrival = null;
        Revision++;
    }

    /// <summary>True when the call is planned and a transit of that plan falls in the closure.</summary>
    public bool IsBlockedBy(Closure closure, IReadOnlyList<HarbourRules> rules)
    {
        if (Status != CallStatus.Planned || PlannedArrival is not { } arrival)
        {
            return false;
        }

        var transit = new RulesBook(rules).At(arrival.UtcTicks).Transit;
        var movement = Movement.Of(arrival.UtcTicks, TimeSpan.FromMinutes(StayMinutes).Ticks, transit.Ticks);
        return movement.TransitOverlaps(new Period(closure.From.UtcTicks, closure.To.UtcTicks));
    }

    /// <summary>The planned berth and time stay for reference; they no longer block other ships.</summary>
    public void RequireReplan()
    {
        EnsureNotCancelled();
        Status = CallStatus.NeedsReplan;
        Revision++;
    }

    private void EnsureNotCancelled()
    {
        if (Status == CallStatus.Cancelled)
        {
            throw new InvalidOperationException("A cancelled call cannot change.");
        }
    }
}

using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that wants to visit the harbour. Every change raises the revision and writes one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> history = [];

    private ShipCall()
    {
    }

    public ShipCall(string vesselName, Visit visit, int priority, DateTimeOffset now)
    {
        PublicId = visit.CallId;
        VesselName = vesselName;
        Length = visit.VesselLength;
        Draught = visit.Draught;
        NeedsShorePower = visit.NeedsShorePower;
        RequestedArrival = visit.RequestedArrival;
        StayMinutes = (int)visit.Stay.TotalMinutes;
        Priority = priority;
        Status = CallStatus.Waiting;
        Record(now, CallEventKind.Created, $"Requested {Text(RequestedArrival)} for {StayMinutes} minutes");
    }

    public long Id { get; private set; }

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

    public int Revision { get; private set; }

    public IReadOnlyCollection<CallEvent> History => history;

    public Visit Visit =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>False for a call that is cancelled or that changed after the reader saw it.</summary>
    public bool CanChangeFrom(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    /// <summary>When the planned visit uses the channel and the berth, or null without a planned arrival.</summary>
    public VisitTimes? PlannedTimes(IReadOnlyList<HarbourRules> versions) =>
        PlannedArrival is { } arrival ? VisitTimes.For(arrival, Visit.Stay, versions.InForceAt(arrival)) : null;

    public void Plan(Slot slot, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        Record(now, kind, $"Berth {slot.BerthCode}, {Text(slot.Arrival)}");
    }

    public void LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(now, CallEventKind.ClosureAffected, $"Closed {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}");
    }

    public void Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        Record(now, CallEventKind.Cancelled, "Cancelled by the planner");
    }

    private static string Text(DateTimeOffset at) => at.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private void Record(DateTimeOffset now, CallEventKind kind, string details)
    {
        Revision++;
        history.Add(new CallEvent(this, now, kind, details));
    }
}

using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship call through its life. Every change raises the revision and writes one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> _history = [];

    private ShipCall(string vesselName)
    {
        VesselName = vesselName;
    }

    public Guid Id { get; private init; }

    public string VesselName { get; private init; }

    public decimal Length { get; private init; }

    public decimal Draught { get; private init; }

    public bool NeedsShorePower { get; private init; }

    public DateTimeOffset RequestedArrival { get; private init; }

    public int StayMinutes { get; private init; }

    public int Priority { get; private init; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; }

    public IReadOnlyCollection<CallEvent> History => _history;

    public static ShipCall Create(string vesselName, Visit visit, int priority, DateTimeOffset now)
    {
        var call = new ShipCall(vesselName)
        {
            Id = visit.CallId,
            Length = visit.VesselLength,
            Draught = visit.Draught,
            NeedsShorePower = visit.NeedsShorePower,
            RequestedArrival = visit.RequestedArrival,
            StayMinutes = (int)visit.Stay.TotalMinutes,
            Priority = priority,
            Status = CallStatus.Waiting,
        };
        call.Record(CallEventKind.Created, $"Asked to arrive {Text(visit.RequestedArrival)}.", now);
        return call;
    }

    /// <summary>True when someone who last saw this revision may still change the call.</summary>
    public bool CanChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public Visit ToVisit() =>
        new(Id, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>The place the ship has now, or null while it has none that counts.</summary>
    public PlannedStay? ToPlannedStay() =>
        this is { Status: CallStatus.Planned, PlannedBerth: { } berth, PlannedArrival: { } arrival }
            ? new PlannedStay(Id, berth, arrival, TimeSpan.FromMinutes(StayMinutes))
            : null;

    public void Plan(Slot slot, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        Record(kind, $"Berth {slot.BerthCode}, arrival {Text(slot.Arrival)}.", now);
    }

    public void LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(
            CallEventKind.ClosureAffected,
            $"The harbour is closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}",
            now);
    }

    public void Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, "The call was cancelled.", now);
    }

    private static string Text(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private void Record(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        _history.Add(new CallEvent(Id, now, kind, details));
    }
}

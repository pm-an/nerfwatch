using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A requested visit and its plan. Every change raises the revision and records what happened.</summary>
public sealed class ShipCall
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";

    private readonly List<CallEvent> events = [];

    private ShipCall()
    {
    }

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; } = "";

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

    public IReadOnlyList<CallEvent> Events => events;

    public static ShipCall Create(string vesselName, Visit visit, int priority, DateTimeOffset now)
    {
        var call = new ShipCall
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
        };
        call.Record(CallEventKind.Created, $"Requested {Format(visit.RequestedArrival)}", now);
        return call;
    }

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    public void PlanAt(Slot slot, DateTimeOffset now)
    {
        var kind = PlannedArrival is null ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        Record(kind, $"Berth {slot.BerthCode}, {Format(slot.Arrival)}", now);
    }

    /// <summary>Keeps the planned berth and time for reference.</summary>
    public void LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, $"Closed from {Format(closure.From)} to {Format(closure.To)}: {closure.Reason}", now);
    }

    public void Cancel(DateTimeOffset now)
    {
        var previous = Status;
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, $"Was {previous}", now);
    }

    private static string Format(DateTimeOffset moment) => moment.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private void Record(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        events.Add(new CallEvent(now, kind, details));
    }
}

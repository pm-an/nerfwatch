using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that asks for a berth. Every change raises the revision and returns the event that records it.</summary>
public sealed class ShipCall
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm";

    private ShipCall()
    {
    }

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; } = null!;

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

    public static CallEvent Create(string vesselName, Visit visit, int priority, DateTimeOffset now)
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
        return call.Change(now, CallEventKind.Created, $"Requested for {Text(visit.RequestedArrival)} UTC.");
    }

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>What the planned stay takes from the harbour, or null when there is no planned berth and time.</summary>
    public Passage? PassageUnder(IReadOnlyList<HarbourRules> rules) =>
        PlannedArrival is { } arrival ? Passage.Of(rules, arrival, TimeSpan.FromMinutes(StayMinutes)) : null;

    public CallEvent PlanAt(Slot slot, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        return Change(now, kind, $"Berth {slot.BerthCode}, {Text(slot.Arrival)} UTC.");
    }

    /// <summary>The closure takes the plan out of force. The old berth and time stay for reference.</summary>
    public CallEvent LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        return Change(
            now,
            CallEventKind.ClosureAffected,
            $"Closed from {Text(closure.From)} to {Text(closure.To)} UTC: {closure.Reason}");
    }

    public CallEvent Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        return Change(now, CallEventKind.Cancelled, "The call was cancelled.");
    }

    private static string Text(DateTimeOffset time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private CallEvent Change(DateTimeOffset now, CallEventKind kind, string details)
    {
        Revision++;
        return new CallEvent(this, now, kind, details);
    }
}

using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that wants to visit the harbour. Every change to it raises the revision and adds one event.</summary>
public sealed class ShipCall
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";

    private readonly List<CallEvent> _events = [];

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
        Change(CallStatus.Waiting, now, CallEventKind.Created, $"{vesselName} asks to arrive at {Text(RequestedArrival)}");
    }

    /// <summary>The key inside the database. Everyone else knows the call by its public id.</summary>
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

    public IReadOnlyCollection<CallEvent> Events => _events;

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>Whether someone who saw the given revision may still change the call.</summary>
    public bool CanChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public void Plan(Slot slot, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        Change(CallStatus.Planned, now, kind, $"Berth {slot.BerthCode}, {Text(slot.Arrival)}");
    }

    /// <summary>Takes the plan out of force. The berth and the time stay for reference.</summary>
    public void RequireNewPlan(Closure closure, DateTimeOffset now) => Change(
        CallStatus.NeedsReplan,
        now,
        CallEventKind.ClosureAffected,
        $"Closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}");

    public void Cancel(DateTimeOffset now) => Change(CallStatus.Cancelled, now, CallEventKind.Cancelled, $"Cancelled while {Status}");

    private void Change(CallStatus status, DateTimeOffset now, CallEventKind kind, string details)
    {
        Status = status;
        Revision++;
        _events.Add(new CallEvent(this, now, kind, details));
    }

    private static string Text(DateTimeOffset time) => time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
}

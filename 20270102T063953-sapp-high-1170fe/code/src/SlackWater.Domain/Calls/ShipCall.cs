using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship that wants to visit the harbour. Every change raises the revision and writes one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> events = [];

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
        Record(CallEventKind.Created, now, $"Asked for {Written(RequestedArrival)}");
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

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; }

    public IReadOnlyCollection<CallEvent> Events => events;

    public bool CanChangeFrom(int expectedRevision) =>
        Status != CallStatus.Cancelled && Revision == expectedRevision;

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    public void Plan(string berth, DateTimeOffset arrival, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berth;
        PlannedArrival = arrival;
        Record(kind, now, $"Berth {berth}, {Written(arrival)}");
    }

    /// <summary>The planned berth and time stay for reference.</summary>
    public void LosePlanToClosure(string reason, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, now, $"Harbour closed: {reason}");
    }

    public void Cancel(DateTimeOffset now)
    {
        var previous = Status;
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, now, $"Was {previous}");
    }

    private void Record(CallEventKind kind, DateTimeOffset now, string details)
    {
        Revision++;
        events.Add(new CallEvent(this, now, kind, details));
    }

    private static string Written(DateTimeOffset at) =>
        at.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}

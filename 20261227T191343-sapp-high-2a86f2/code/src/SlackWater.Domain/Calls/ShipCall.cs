using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship call. Every change raises the revision and adds one event.</summary>
public sealed class ShipCall
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm";

    private readonly List<CallEvent> events = [];

    private ShipCall(string vesselName) => VesselName = vesselName;

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; }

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

    public IReadOnlyCollection<CallEvent> Events => events;

    public static ShipCall Create(CallRequest request, DateTimeOffset now)
    {
        var call = new ShipCall(request.VesselName)
        {
            PublicId = Guid.NewGuid(),
            Length = request.Length,
            Draught = request.Draught,
            NeedsShorePower = request.NeedsShorePower,
            RequestedArrival = request.RequestedArrival,
            StayMinutes = request.StayMinutes,
            Priority = request.Priority,
            Status = CallStatus.Waiting,
        };
        call.Record(CallEventKind.Created, $"Requested for {Format(request.RequestedArrival)}, priority {request.Priority}.", now);
        return call;
    }

    /// <summary>Whether a change that was based on the given revision may still be made.</summary>
    public bool CanChangeFrom(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public void PlanAt(string berthCode, DateTimeOffset arrival, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        (Status, PlannedBerth, PlannedArrival) = (CallStatus.Planned, berthCode, arrival);
        Record(kind, $"Berth {berthCode}, {Format(arrival)}.", now);
    }

    /// <summary>The planned berth and time stay for reference, but no longer block other calls.</summary>
    public void RequireReplan(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, $"Closed from {Format(closure.From)} to {Format(closure.To)}: {closure.Reason}", now);
    }

    public void Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, "The call was cancelled.", now);
    }

    private static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture) + " UTC";

    private void Record(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        events.Add(new CallEvent(now, kind, details));
    }
}

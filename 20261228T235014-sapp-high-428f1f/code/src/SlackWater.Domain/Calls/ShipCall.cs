using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship that wants to come in. Every change raises the revision and adds one event.</summary>
public sealed class ShipCall
{
    public const int DefaultPriority = 1;

    private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";

    private readonly List<CallEvent> events = [];

    private ShipCall(
        Guid publicId,
        string vesselName,
        decimal length,
        decimal draught,
        bool needsShorePower,
        DateTimeOffset requestedArrival,
        int stayMinutes,
        int priority)
    {
        PublicId = publicId;
        VesselName = vesselName;
        Length = length;
        Draught = draught;
        NeedsShorePower = needsShorePower;
        RequestedArrival = requestedArrival;
        StayMinutes = stayMinutes;
        Priority = priority;
    }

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

    public static ShipCall Create(Visit visit, string vesselName, int priority, DateTimeOffset now)
    {
        var call = new ShipCall(
            visit.CallId,
            vesselName,
            visit.VesselLength,
            visit.Draught,
            visit.NeedsShorePower,
            visit.RequestedArrival,
            (int)visit.Stay.TotalMinutes,
            priority);
        call.Change(CallStatus.Waiting, CallEventKind.Created, $"Requested for {Text(visit.RequestedArrival)}", now);
        return call;
    }

    public bool CanChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public Visit ToVisit() =>
        new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>When the ship uses the channel and its berth, or null as long as it has no slot.</summary>
    public VisitTimes? PlannedTimes(IReadOnlyList<HarbourRules> rules) => PlannedArrival is { } arrival
        ? VisitTimes.At(arrival, TimeSpan.FromMinutes(StayMinutes), rules)
        : null;

    public void Plan(string berth, DateTimeOffset arrival, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = berth;
        PlannedArrival = arrival;
        Change(CallStatus.Planned, kind, $"Berth {berth}, {Text(arrival)}", now);
    }

    /// <summary>The planned berth and time stay for reference.</summary>
    public void LoseSlotTo(HarbourClosure closure, DateTimeOffset now) =>
        Change(
            CallStatus.NeedsReplan,
            CallEventKind.ClosureAffected,
            $"Harbour closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}",
            now);

    public void Cancel(DateTimeOffset now) => Change(CallStatus.Cancelled, CallEventKind.Cancelled, "Call cancelled", now);

    private static string Text(DateTimeOffset time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private void Change(CallStatus status, CallEventKind kind, string details, DateTimeOffset now)
    {
        Status = status;
        Revision++;
        events.Add(new CallEvent(PublicId, now, kind, details));
    }
}

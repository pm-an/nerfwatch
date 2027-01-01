using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship call. Every change raises the revision and adds one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> _events = [];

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

    public IReadOnlyCollection<CallEvent> Events => _events;

    public Visit Visit => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>The stay as planned, also when a closure took it away; null when the call was never planned.</summary>
    public PlannedStay? PlannedStay => PlannedBerth is { } berth && PlannedArrival is { } arrival
        ? new PlannedStay(PublicId, berth, arrival, TimeSpan.FromMinutes(StayMinutes))
        : null;

    public static ShipCall Create(string vesselName, Visit visit, int priority, DateTimeOffset now)
    {
        var call = new ShipCall(vesselName)
        {
            PublicId = visit.CallId,
            Length = visit.VesselLength,
            Draught = visit.Draught,
            NeedsShorePower = visit.NeedsShorePower,
            RequestedArrival = visit.RequestedArrival,
            StayMinutes = (int)visit.Stay.TotalMinutes,
            Priority = priority,
            Status = CallStatus.Waiting,
        };
        call.Record(CallEventKind.Created, now, $"Asked for {Text(visit.RequestedArrival)}, stay {call.StayMinutes} minutes, priority {priority}");
        return call;
    }

    /// <summary>False when the call is cancelled or has changed since the revision.</summary>
    public bool CanChangeFrom(int revision) => Status != CallStatus.Cancelled && Revision == revision;

    public void Plan(string berthCode, DateTimeOffset arrival, DateTimeOffset now)
    {
        var next = $"Berth {berthCode}, {Text(arrival)}";
        var (kind, details) = PlannedArrival is { } earlier
            ? (CallEventKind.Replanned, $"{next}. Before: berth {PlannedBerth}, {Text(earlier)}")
            : (CallEventKind.Planned, next);
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        Record(kind, now, details);
    }

    /// <summary>The planned berth and arrival stay for reference, but no longer block others.</summary>
    public void LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, now, $"Closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}");
    }

    public void Cancel(DateTimeOffset now)
    {
        var details = $"Status before: {Status}";
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, now, details);
    }

    private static string Text(DateTimeOffset time) => time.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private void Record(CallEventKind kind, DateTimeOffset now, string details)
    {
        Revision++;
        _events.Add(new CallEvent(now, kind, details));
    }
}

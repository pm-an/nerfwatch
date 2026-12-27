using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that wants a berth. Every change raises the revision and yields the event that must be saved with it.</summary>
public sealed class ShipCall
{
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

    public TimeSpan Stay { get; private set; }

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
            Stay = visit.Stay,
            Priority = priority,
            Status = CallStatus.Waiting,
        };
        return call.Changed(CallEventKind.Created, $"Requested {Written(visit.RequestedArrival)}", now);
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    public CallEvent Plan(string berthCode, DateTimeOffset arrival, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        return Changed(kind, $"Berth {berthCode}, {Written(arrival)}", now);
    }

    public CallEvent LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        return Changed(CallEventKind.ClosureAffected, $"Closed {Written(closure.From)} to {Written(closure.To)}: {closure.Reason}", now);
    }

    public CallEvent Cancel(DateTimeOffset now)
    {
        var before = Status;
        Status = CallStatus.Cancelled;
        return Changed(CallEventKind.Cancelled, $"Was {before}", now);
    }

    private static string Written(DateTimeOffset moment) =>
        moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private CallEvent Changed(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        return new CallEvent(this, kind, details, now);
    }
}

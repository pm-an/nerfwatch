using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that wants to visit the harbour. Every change raises the revision and gives the event to record.</summary>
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

    public int StayMinutes { get; private set; }

    public int Priority { get; private set; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; }

    public static (ShipCall Call, CallEvent Created) Create(string vesselName, Visit visit, int priority, DateTimeOffset now)
    {
        var call = new ShipCall
        {
            PublicId = visit.CallId,
            VesselName = vesselName,
            Length = visit.VesselLength,
            Draught = visit.Draught,
            NeedsShorePower = visit.NeedsShorePower,
            RequestedArrival = visit.RequestedArrival.ToUniversalTime(),
            StayMinutes = (int)visit.Stay.TotalMinutes,
            Priority = priority,
            Status = CallStatus.Waiting,
        };
        return (call, call.Change(now, CallEventKind.Created, $"{vesselName} asks to arrive at {Text(call.RequestedArrival)}."));
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    /// <summary>A change is only welcome from someone who saw the latest state, and never after a cancellation.</summary>
    public bool AcceptsChange(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public CallEvent Plan(string berthCode, DateTimeOffset arrival, DateTimeOffset now)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival.ToUniversalTime();
        return Change(now, kind, $"Berth {berthCode} at {Text(arrival)}.");
    }

    public CallEvent LosePlanTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        return Change(now, CallEventKind.ClosureAffected, $"The harbour is closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}");
    }

    public CallEvent Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        return Change(now, CallEventKind.Cancelled, "The call is cancelled.");
    }

    private CallEvent Change(DateTimeOffset now, CallEventKind kind, string details)
    {
        Revision++;
        return new CallEvent(this, now, kind, details);
    }

    private static string Text(DateTimeOffset moment) =>
        moment.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}

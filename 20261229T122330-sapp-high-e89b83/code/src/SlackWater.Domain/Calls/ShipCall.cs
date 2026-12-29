using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship call. Every change raises the revision and returns the event that belongs to it.</summary>
public sealed class ShipCall
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm";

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

    public static (ShipCall Call, CallEvent Event) Create(NewCall request, DateTimeOffset now)
    {
        var call = new ShipCall
        {
            PublicId = Guid.CreateVersion7(now),
            VesselName = request.VesselName,
            Length = request.Length,
            Draught = request.Draught,
            NeedsShorePower = request.NeedsShorePower,
            RequestedArrival = request.RequestedArrival,
            Stay = request.Stay,
            Priority = request.Priority,
            Status = CallStatus.Waiting,
        };
        return (call, call.Change(CallEventKind.Created, $"Requested for {Format(request.RequestedArrival)}", now));
    }

    /// <summary>False when somebody changed the call since this revision, or when it is cancelled for good.</summary>
    public bool CanChange(int expectedRevision) => Revision == expectedRevision && Status != CallStatus.Cancelled;

    public CallEvent Plan(Slot slot, DateTimeOffset now)
    {
        var kind = PlannedBerth is null ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        return Change(kind, $"Berth {slot.BerthCode} at {Format(slot.Arrival)}", now);
    }

    public CallEvent LoseSlotTo(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        return Change(
            CallEventKind.ClosureAffected,
            $"Closed from {Format(closure.From)} to {Format(closure.To)}: {closure.Reason}",
            now);
    }

    public CallEvent Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        return Change(CallEventKind.Cancelled, "Call cancelled", now);
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    private static string Format(DateTimeOffset at) => at.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private CallEvent Change(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        return new CallEvent(this, kind, details, now);
    }
}

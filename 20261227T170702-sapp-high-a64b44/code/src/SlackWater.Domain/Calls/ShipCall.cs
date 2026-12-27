using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>A ship that wants to visit the harbour. Every change raises the revision and leaves a <see cref="CallChange"/>.</summary>
public sealed class ShipCall
{
    private readonly List<CallChange> _changes = [];

    public ShipCall(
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

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; }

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

    public Visit Visit => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, TimeSpan.FromMinutes(StayMinutes));

    public static ShipCall Register(
        string vesselName,
        decimal length,
        decimal draught,
        bool needsShorePower,
        DateTimeOffset requestedArrival,
        int stayMinutes,
        int priority)
    {
        var call = new ShipCall(
            Guid.NewGuid(), vesselName, length, draught, needsShorePower, requestedArrival, stayMinutes, priority);
        call.Record(CallEventKind.Created, $"{vesselName} asks to arrive at {Write(requestedArrival)}");
        return call;
    }

    /// <summary>Whether a change that was based on this revision may go ahead.</summary>
    public bool Accepts(int expectedRevision) => Status != CallStatus.Cancelled && Revision == expectedRevision;

    public void Plan(string berth, DateTimeOffset arrival)
    {
        var kind = PlannedArrival is null ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berth;
        PlannedArrival = arrival;
        Record(kind, $"Berth {berth} at {Write(arrival)}");
    }

    public void LoseSlotTo(Closure closure)
    {
        ArgumentNullException.ThrowIfNull(closure);
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, $"Harbour closed from {Write(closure.From)} to {Write(closure.To)}: {closure.Reason}");
    }

    public void Cancel()
    {
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, $"{VesselName} does not come");
    }

    /// <summary>The changes since the last time this was asked, oldest first.</summary>
    public IReadOnlyList<CallChange> TakeChanges()
    {
        CallChange[] changes = [.. _changes];
        _changes.Clear();
        return changes;
    }

    private static string Write(DateTimeOffset time) => time.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private void Record(CallEventKind kind, string details)
    {
        Revision++;
        _changes.Add(new CallChange(kind, details));
    }
}

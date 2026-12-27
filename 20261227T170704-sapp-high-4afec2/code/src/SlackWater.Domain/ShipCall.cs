using System.Globalization;

namespace SlackWater.Domain;

/// <summary>A ship that wants to visit the harbour. Every change raises the revision and adds one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> events = [];

    public long Id { get; private set; }

    public Guid PublicId { get; private set; } = Guid.CreateVersion7();

    public required string VesselName { get; init; }

    public required decimal Length { get; init; }

    public required decimal Draught { get; init; }

    public required bool NeedsShorePower { get; init; }

    public required DateTimeOffset RequestedArrival { get; init; }

    public required TimeSpan Stay { get; init; }

    public required int Priority { get; init; }

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; }

    public IReadOnlyCollection<CallEvent> Events => events;

    public void Register(DateTimeOffset now) =>
        Record(CallEventKind.Created, $"{VesselName} asked to arrive at {Text(RequestedArrival)}.", now);

    public void Plan(Slot slot, DateTimeOffset now)
    {
        var kind = PlannedBerth is null ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = slot.BerthCode;
        PlannedArrival = slot.Arrival;
        Status = CallStatus.Planned;
        Record(kind, $"Berth {slot.BerthCode}, arrival {Text(slot.Arrival)}.", now);
    }

    /// <summary>The berth and the time stay for reference, but no longer block others.</summary>
    public void RequireNewPlan(Closure closure, DateTimeOffset now)
    {
        Status = CallStatus.NeedsReplan;
        Record(CallEventKind.ClosureAffected, $"Harbour closed from {Text(closure.From)} to {Text(closure.To)}: {closure.Reason}", now);
    }

    public void Cancel(DateTimeOffset now)
    {
        Status = CallStatus.Cancelled;
        Record(CallEventKind.Cancelled, "The call was cancelled.", now);
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>The place the ship holds, or null when it holds none.</summary>
    public PlannedStay? CurrentStay => (Status, PlannedBerth, PlannedArrival) is (CallStatus.Planned, { } berth, { } arrival)
        ? new PlannedStay(PublicId, berth, arrival, Stay)
        : null;

    private void Record(CallEventKind kind, string details, DateTimeOffset now)
    {
        Revision++;
        events.Add(new CallEvent { At = now, Kind = kind, Details = details });
    }

    private static string Text(DateTimeOffset moment) =>
        moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}

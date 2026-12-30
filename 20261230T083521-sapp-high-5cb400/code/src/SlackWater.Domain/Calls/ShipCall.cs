using System.Globalization;

namespace SlackWater.Domain.Calls;

/// <summary>What a ship asks for when it calls.</summary>
public sealed record CallRequest(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority);

/// <summary>A ship call. Every change grows the revision and adds one event.</summary>
public sealed class ShipCall
{
    private readonly List<CallEvent> _events = [];

    private ShipCall()
    {
    }

    public int Id { get; private set; }

    public Guid PublicId { get; private set; }

    public string VesselName { get; private set; } = string.Empty;

    public decimal Length { get; private set; }

    public decimal Draught { get; private set; }

    public bool NeedsShorePower { get; private set; }

    public DateTimeOffset RequestedArrival { get; private set; }

    public int StayMinutes { get; private set; }

    public int Priority { get; private set; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    /// <summary>Start of the way in. Kept with <see cref="VisitEnd"/> so that storage can find visits by time.</summary>
    public DateTimeOffset? VisitStart { get; private set; }

    /// <summary>End of the way out.</summary>
    public DateTimeOffset? VisitEnd { get; private set; }

    public int Revision { get; private set; }

    public IReadOnlyCollection<CallEvent> Events => _events;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public static ShipCall Register(CallRequest request, DateTimeOffset now)
    {
        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = request.VesselName,
            Length = request.Length,
            Draught = request.Draught,
            NeedsShorePower = request.NeedsShorePower,
            RequestedArrival = request.RequestedArrival.ToUniversalTime(),
            StayMinutes = request.StayMinutes,
            Priority = request.Priority,
            Status = CallStatus.Waiting,
        };
        call.Record(now, CallEventKind.Created, $"Requested arrival {Format(call.RequestedArrival)}, stay {call.StayMinutes} min");
        return call;
    }

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>The caller has checked that the harbour allows this plan.</summary>
    public void Plan(string berthCode, DateTimeOffset arrival, TimeSpan transit, DateTimeOffset now)
    {
        EnsureNotCancelled();
        var kind = PlannedArrival is null ? CallEventKind.Planned : CallEventKind.Replanned;
        Status = CallStatus.Planned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival.ToUniversalTime();
        VisitStart = PlannedArrival - transit;
        VisitEnd = PlannedArrival + Stay + transit;
        Record(now, kind, $"Berth {berthCode}, arrival {Format(arrival)}");
    }

    /// <summary>A planned call whose way in or out is closed needs a new plan. It keeps the old one for reference.</summary>
    public bool ApplyClosure(Closure closure, TimeSpan transit, DateTimeOffset now)
    {
        if (Status != CallStatus.Planned || PlannedArrival is not { } arrival || !HarbourCalendar.Closes(closure, arrival, Stay, transit))
        {
            return false;
        }

        Status = CallStatus.NeedsReplan;
        Record(now, CallEventKind.ClosureAffected, $"Closed from {Format(closure.From)} to {Format(closure.To)}: {closure.Reason}");
        return true;
    }

    public void Cancel(DateTimeOffset now)
    {
        EnsureNotCancelled();
        Status = CallStatus.Cancelled;
        Record(now, CallEventKind.Cancelled, "Call cancelled");
    }

    private static string Format(DateTimeOffset moment) =>
        moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture);

    private void EnsureNotCancelled()
    {
        if (Status == CallStatus.Cancelled)
        {
            throw new InvalidOperationException("A cancelled call cannot change.");
        }
    }

    private void Record(DateTimeOffset now, CallEventKind kind, string details)
    {
        Revision++;
        _events.Add(new CallEvent(this, now, kind, details));
    }
}

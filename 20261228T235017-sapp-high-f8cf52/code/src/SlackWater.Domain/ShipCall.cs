using System.Linq.Expressions;

namespace SlackWater.Domain;

/// <summary>A ship that wants to visit, and where its plan stands.</summary>
public sealed class ShipCall
{
    public int Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required string VesselName { get; init; }

    public required decimal Length { get; init; }

    public required decimal Draught { get; init; }

    public required bool NeedsShorePower { get; init; }

    public required DateTimeOffset RequestedArrival { get; init; }

    public required int StayMinutes { get; init; }

    public required int Priority { get; init; }

    public CallStatus Status { get; private set; }

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public DateTimeOffset? PlannedDeparture { get; private set; }

    /// <summary>When the way in starts, by the rules valid at the planned arrival.</summary>
    public DateTimeOffset? ChannelFrom { get; private set; }

    /// <summary>When the way out ends, by the rules valid at the planned arrival.</summary>
    public DateTimeOffset? ChannelUntil { get; private set; }

    public int Revision { get; private set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    /// <summary>Planned calls whose visit, both transits included, overlaps the period, and every call still to plan.</summary>
    public static Expression<Func<ShipCall, bool>> OnBoard(DateTimeOffset from, DateTimeOffset to) =>
        call => call.Status == CallStatus.Waiting
            || call.Status == CallStatus.NeedsReplan
            || (call.Status == CallStatus.Planned && call.ChannelFrom < to && call.ChannelUntil > from);

    /// <summary>Planned calls with a way in or a way out that overlaps the period.</summary>
    public static Expression<Func<ShipCall, bool>> InTransitDuring(DateTimeOffset from, DateTimeOffset to) =>
        call => call.Status == CallStatus.Planned
            && ((call.ChannelFrom < to && call.PlannedArrival > from)
                || (call.PlannedDeparture < to && call.ChannelUntil > from));

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    /// <summary>False for a cancelled call and for a change made from an old revision.</summary>
    public bool CanChangeFrom(int expectedRevision) =>
        Status != CallStatus.Cancelled && Revision == expectedRevision;

    public CallEventKind Plan(string berthCode, DateTimeOffset arrival, TimeSpan transit)
    {
        var kind = Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        PlannedBerth = berthCode;
        PlannedArrival = arrival;
        PlannedDeparture = arrival + Stay;
        ChannelFrom = arrival - transit;
        ChannelUntil = PlannedDeparture + transit;
        MoveTo(CallStatus.Planned);
        return kind;
    }

    /// <summary>The planned berth and time stay for reference and no longer block others.</summary>
    public void RequireReplan() => MoveTo(CallStatus.NeedsReplan);

    public void Cancel() => MoveTo(CallStatus.Cancelled);

    private void MoveTo(CallStatus status)
    {
        Status = status;
        Revision++;
    }
}

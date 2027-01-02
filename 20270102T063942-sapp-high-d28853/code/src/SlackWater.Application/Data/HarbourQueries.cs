using SlackWater.Domain;

namespace SlackWater.Application.Data;

internal static class HarbourQueries
{
    /// <summary>The tide points in a period and the nearest one on each side.</summary>
    public static IQueryable<TidePoint> Around(this IQueryable<TidePoint> tides, DateTimeOffset from, DateTimeOffset to) =>
        tides
            .Where(point =>
                point.At >= (tides.Where(before => before.At < from).Max(before => (DateTimeOffset?)before.At) ?? from)
                && point.At <= (tides.Where(after => after.At > to).Min(after => (DateTimeOffset?)after.At) ?? to))
            .OrderBy(point => point.At);

    /// <summary>Planned calls whose stay touches a period.</summary>
    public static IQueryable<ShipCall> PlannedWithin(this IQueryable<ShipCall> calls, DateTimeOffset from, DateTimeOffset to) =>
        calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < to
            && call.PlannedArrival!.Value + call.Stay > from);

    /// <summary>The calls a day plan has to place.</summary>
    public static IQueryable<ShipCall> Unplanned(this IQueryable<ShipCall> calls) =>
        calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);
}

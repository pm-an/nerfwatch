using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

internal static class HarbourQueries
{
    /// <summary>Planned calls whose visit, both transits included, overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedIn(this IHarbourDb db, Period period) =>
        from call in db.Calls
        where call.Status == CallStatus.Planned
        let arrival = call.PlannedArrival!.Value
        let transit = db.Rules
            .Where(rules => rules.ValidFrom <= arrival)
            .OrderByDescending(rules => rules.ValidFrom)
            .Select(rules => rules.Transit)
            .First()
        where arrival - transit < period.To && arrival.AddMinutes(call.StayMinutes) + transit > period.From
        select call;

    public static IQueryable<PlannedStay> StaysIn(this IHarbourDb db, Period period) =>
        db.PlannedIn(period)
            .OrderBy(call => call.Id)
            .Select(call => new PlannedStay(
                call.PublicId,
                call.PlannedBerth!,
                call.PlannedArrival!.Value,
                TimeSpan.FromMinutes(call.StayMinutes)));

    public static IQueryable<ShipCall> ToBePlanned(this IHarbourDb db) =>
        db.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    public static IQueryable<AnnouncedClosure> ClosuresIn(this IHarbourDb db, Period period) =>
        db.Closures
            .Where(closure => closure.From < period.To && closure.To > period.From)
            .OrderBy(closure => closure.From);

    /// <summary>The tide points in the period and the nearest one on each side.</summary>
    public static IQueryable<TidePoint> TidesAround(this IHarbourDb db, Period period)
    {
        var before = db.TidePoints.Where(point => point.At < period.From).Select(point => (DateTimeOffset?)point.At);
        var after = db.TidePoints.Where(point => point.At >= period.To).Select(point => (DateTimeOffset?)point.At);
        return db.TidePoints
            .Where(point => point.At >= (before.Max() ?? period.From) && point.At <= (after.Min() ?? period.To))
            .OrderBy(point => point.At);
    }

    /// <summary>Everything that can matter to stays within the period.</summary>
    public static async Task<HarbourState> ReadStateAsync(this IHarbourDb db, Period stays, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var period = stays.Widen(rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround));
        return new HarbourState(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await db.TidesAround(period).AsNoTracking().ToListAsync(cancellationToken),
            rules,
            await db.ClosuresIn(period)
                .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await db.StaysIn(period).ToListAsync(cancellationToken));
    }
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>The parts of the harbour that matter for a period.</summary>
internal static class HarbourQueries
{
    /// <summary>Planned calls whose visit, both transits included, overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedCallsDuring(this ISlackWaterDb db, DateTimeOffset start, DateTimeOffset end) =>
        from call in db.Calls
        where call.Status == CallStatus.Planned
        let transit = db.Rules
            .Where(rules => rules.ValidFrom <= call.PlannedArrival)
            .OrderByDescending(rules => rules.ValidFrom)
            .Select(rules => rules.Transit)
            .First()
        where call.PlannedArrival - transit < end
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) + transit > start
        select call;

    public static IQueryable<HarbourClosure> ClosuresDuring(this ISlackWaterDb db, DateTimeOffset from, DateTimeOffset to) =>
        db.Closures
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .ThenBy(closure => closure.Id);

    /// <summary>Tide points in the period and the nearest one on each side, so that the curve covers all of it.</summary>
    public static IQueryable<TidePoint> TidesAround(this ISlackWaterDb db, DateTimeOffset from, DateTimeOffset to) =>
        db.Tides
            .Where(tide => tide.At >= (db.Tides.Where(before => before.At < from).Max(before => (DateTimeOffset?)before.At) ?? from)
                && tide.At <= (db.Tides.Where(after => after.At > to).Min(after => (DateTimeOffset?)after.At) ?? to))
            .OrderBy(tide => tide.At);

    /// <summary>Everything that can matter for visits with stays in the period.</summary>
    public static async Task<HarbourState> LoadHarbourAsync(
        this ISlackWaterDb db, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var reach = rules.Max(version => version.Transit + version.Turnaround);
        var (start, end) = (from.Shift(-reach), to.Shift(reach));
        var stays = await db.PlannedCallsDuring(start, end)
            .Select(call => new { call.PublicId, call.PlannedBerth, call.PlannedArrival, call.StayMinutes })
            .ToListAsync(cancellationToken);

        return new HarbourState(
            await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
            await db.TidesAround(start, end).AsNoTracking().ToListAsync(cancellationToken),
            rules,
            await db.ClosuresDuring(start, end)
                .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            [.. stays.Select(stay => new PlannedStay(
                stay.PublicId, stay.PlannedBerth!, stay.PlannedArrival!.Value, TimeSpan.FromMinutes(stay.StayMinutes)))]);
    }
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

internal static class HarbourQueries
{
    /// <summary>The harbour with every planned stay, except those of the given calls.</summary>
    public static async Task<HarbourState> LoadStateAsync(
        this IHarbourDb db,
        IReadOnlyCollection<Guid> withoutCalls,
        CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var tides = await db.Tides.AsNoTracking().OrderBy(point => point.At).ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned && !withoutCalls.Contains(call.Id))
            .Select(call => new PlannedStay(
                call.Id,
                call.PlannedBerth!,
                call.PlannedArrival!.Value,
                TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        return new HarbourState(berths, tides, rules, closures, stays);
    }

    public static IQueryable<ShipCall> WithoutPlan(this IQueryable<ShipCall> calls) =>
        calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    /// <summary>Planned calls whose visit, both transits included, overlaps a period.</summary>
    public static IQueryable<ShipCall> PlannedDuring(this IHarbourDb db, DateTimeOffset start, DateTimeOffset end) =>
        from call in db.Calls
        where call.Status == CallStatus.Planned
        let transit = db.Rules
            .Where(version => version.ValidFrom <= call.PlannedArrival)
            .OrderByDescending(version => version.ValidFrom)
            .Select(version => version.Transit)
            .FirstOrDefault()
        where call.PlannedArrival - transit < end
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) + transit > start
        select call;
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

internal static class HarbourQueries
{
    /// <summary>Planned calls whose visit, with both transits, overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedDuring(this IHarbourStore store, DateTimeOffset from, DateTimeOffset to) =>
        store.Calls
            .Where(call => call.Status == CallStatus.Planned)
            .Select(call => new
            {
                Call = call,
                Transit = store.Rules
                    .Where(version => version.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(version => version.ValidFrom)
                    .Select(version => version.Transit)
                    .FirstOrDefault(),
            })
            .Where(visit => visit.Call.PlannedArrival - visit.Transit < to
                && visit.Call.PlannedArrival + visit.Call.Stay + visit.Transit > from)
            .Select(visit => visit.Call);

    /// <summary>Tide points from the period plus the nearest one on each side, in order of time.</summary>
    public static IQueryable<TidePoint> TidesAround(this IHarbourStore store, DateTimeOffset from, DateTimeOffset to) =>
        store.Tides
            .Where(point => !store.Tides.Any(nearer => nearer.At < from && nearer.At > point.At)
                && !store.Tides.Any(nearer => nearer.At >= to && nearer.At < point.At))
            .OrderBy(point => point.At);

    public static IQueryable<HarbourClosure> ClosuresDuring(this IHarbourStore store, DateTimeOffset from, DateTimeOffset to) =>
        store.Closures.Where(closure => closure.From < to && closure.To > from).OrderBy(closure => closure.From);

    /// <summary>Everything that can matter to a visit between the two moments, transits not included.</summary>
    public static async Task<HarbourState> ReadStateAsync(
        this IHarbourStore store, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rules = await store.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var margin = rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround);
        var (start, end) = (from.AddWithinCalendar(-margin), to.AddWithinCalendar(margin));

        var berths = await store.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var tides = await store.TidesAround(start, end).AsNoTracking().ToListAsync(cancellationToken);
        var closures = await store.ClosuresDuring(start, end)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await store.PlannedDuring(start, end)
            .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))
            .ToListAsync(cancellationToken);
        return new HarbourState(berths, tides, rules, closures, stays);
    }
}

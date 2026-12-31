using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

internal static class HarbourQueries
{
    /// <summary>The tide points in a period plus the nearest one on each side.</summary>
    public static IQueryable<TidePoint> TidesAround(this IHarbourDb db, DateTimeOffset from, DateTimeOffset to) => db.Tides
        .AsNoTracking()
        .Where(point =>
            point.At >= (db.Tides.Where(other => other.At < from).Max(other => (DateTimeOffset?)other.At) ?? from)
            && point.At <= (db.Tides.Where(other => other.At > to).Min(other => (DateTimeOffset?)other.At) ?? to))
        .OrderBy(point => point.At);

    /// <summary>
    /// The codes a plan may name. Compared in memory: what a request calls a berth may be a text
    /// the database cannot even take as a parameter.
    /// </summary>
    public static async Task<HashSet<string>> BerthCodesAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        await db.Berths.Select(berth => berth.Code).ToHashSetAsync(cancellationToken);

    /// <summary>Planned calls whose stay overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedBetween(this IQueryable<ShipCall> calls, DateTimeOffset from, DateTimeOffset to) =>
        calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < to
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from);

    public static TimeSpan LongestTransit(this IReadOnlyList<HarbourRules> rules) => rules.Max(version => version.Transit);

    /// <summary>The stay of a call that has a planned berth and arrival.</summary>
    public static PlannedStay ToPlannedStay(this ShipCall call) =>
        new(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay);
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

internal static class HarbourQueries
{
    public static async Task<HarbourState> ReadStateAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        new(
            await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
            await db.TidePoints.AsNoTracking().ToListAsync(cancellationToken),
            await db.HarbourRules.AsNoTracking().ToListAsync(cancellationToken),
            await db.Closures.Select(closure => new Closure(closure.From, closure.To, closure.Reason)).ToListAsync(cancellationToken),
            await db.Calls
                .Where(call => call.Status == CallStatus.Planned)
                .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))
                .ToListAsync(cancellationToken));

    public static IQueryable<ShipCall> WithoutPlan(this IQueryable<ShipCall> calls) =>
        calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    /// <summary>
    /// Planned calls whose visit may touch the period. It uses the longest transit of all versions of the rules;
    /// which version counts for a call is decided by <see cref="HarbourTraffic"/>.
    /// </summary>
    public static IQueryable<ShipCall> PlannedNear(
        this IQueryable<ShipCall> calls, IReadOnlyList<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to)
    {
        var longestTransit = rules.Max(version => version.Transit);
        return calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival - longestTransit < to
            && call.PlannedArrival + call.Stay + longestTransit > from);
    }

    public static void Record(this IHarbourDb db, CallEvent callEvent)
    {
        db.CallEvents.Add(callEvent);
        db.OutboxMessages.Add(OutboxMessage.About(callEvent));
    }
}

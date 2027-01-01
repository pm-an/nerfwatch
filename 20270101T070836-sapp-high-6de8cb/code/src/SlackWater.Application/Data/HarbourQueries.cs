using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

internal static class HarbourQueries
{
    public static Task<List<Berth>> BerthsAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);

    /// <summary>For matching in memory: a code a client made up never goes to the database.</summary>
    public static Task<List<string>> BerthCodesAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);

    public static Task<List<HarbourRules>> RulesAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>The points in the period and the nearest one on each side.</summary>
    public static async Task<List<TidePoint>> TidesAsync(
        this IHarbourDb db, Interval period, CancellationToken cancellationToken)
    {
        var tides = db.Tides.AsNoTracking();
        var before = await tides.Where(tide => tide.At < period.From)
            .OrderByDescending(tide => tide.At).Take(1).ToListAsync(cancellationToken);
        var within = await tides.Where(tide => tide.At >= period.From && tide.At <= period.To)
            .OrderBy(tide => tide.At).ToListAsync(cancellationToken);
        var after = await tides.Where(tide => tide.At > period.To)
            .OrderBy(tide => tide.At).Take(1).ToListAsync(cancellationToken);
        return [.. before, .. within, .. after];
    }

    public static IQueryable<ClosureEntry> ClosuresIn(this IHarbourDb db, Interval period) =>
        db.Closures.AsNoTracking()
            .Where(closure => closure.From < period.To && closure.To > period.From)
            .OrderBy(closure => closure.From);

    /// <summary>Planned calls whose stay, widened by the margin on both sides, overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedIn(this IHarbourDb db, Interval period, TimeSpan margin)
    {
        var latestArrival = period.To + margin;
        var earliestDeparture = period.From - margin;
        return db.Calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < latestArrival
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > earliestDeparture);
    }

    /// <summary>The calls that wait or need a new plan.</summary>
    public static IQueryable<ShipCall> OpenCalls(this IHarbourDb db) =>
        db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId);

    /// <summary>The call, tracked for a change, unless it is unknown or no longer at the expected revision.</summary>
    public static async Task<Result<ShipCall>> CallToChangeAsync(
        this IHarbourDb db, Guid callId, int expectedRevision, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == callId, cancellationToken);
        if (call is null)
        {
            return new Missing(ErrorTexts.UnknownCall);
        }

        return call.AcceptsChangeTo(expectedRevision) ? call : new Conflict(ErrorTexts.StaleCall);
    }

    public static TimeSpan LongestTransit(this IEnumerable<HarbourRules> rules) => rules.Max(version => version.Transit);

    /// <summary>Everything the rules need to judge visits that arrive and stay within the period.</summary>
    public static async Task<HarbourState> StateAsync(
        this IHarbourDb db, Interval period, CancellationToken cancellationToken)
    {
        var rules = await db.RulesAsync(cancellationToken);
        var margin = rules.LongestTransit() + rules.Max(version => version.Turnaround);
        var wide = new Interval(period.From - margin, period.To + margin);
        var closures = await db.ClosuresIn(wide)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var planned = await db.PlannedIn(wide, margin).AsNoTracking()
            .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))
            .ToListAsync(cancellationToken);
        return new HarbourState(
            await db.BerthsAsync(cancellationToken),
            await db.TidesAsync(wide, cancellationToken),
            rules,
            closures,
            planned);
    }
}

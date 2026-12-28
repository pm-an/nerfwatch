using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>Reads the part of the harbour that matters for a stretch of time.</summary>
internal sealed class HarbourReader(ISlackWaterDb db)
{
    /// <summary>The state that decides about stays that begin and end within the period.</summary>
    public async Task<HarbourState> ReadStateAsync(Period stays, CancellationToken cancellationToken)
    {
        var rules = await ReadRulesAsync(cancellationToken);

        // Two transits or a turnaround may lie between a stay and another ship that still gets in its way.
        var reach = (2 * LongestTransit(rules)) + rules.Max(version => version.Turnaround);
        var period = new Period(stays.From - reach, stays.To + reach);
        return new HarbourState(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await ReadTidesAsync(period, cancellationToken),
            rules,
            await ClosuresDuring(period)
                .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await PlannedStaysDuring(period)
                .Select(call => new PlannedStay(
                    call.PublicId,
                    call.PlannedBerth!,
                    call.PlannedArrival!.Value,
                    TimeSpan.FromMinutes(call.StayMinutes)))
                .ToListAsync(cancellationToken));
    }

    public Task<List<HarbourRules>> ReadRulesAsync(CancellationToken cancellationToken) =>
        db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>The tide points in the period and the nearest one on each side.</summary>
    public Task<List<TidePoint>> ReadTidesAsync(Period period, CancellationToken cancellationToken)
    {
        var before = db.TidePoints.Where(point => point.At < period.From);
        var after = db.TidePoints.Where(point => point.At >= period.To);
        return db.TidePoints
            .AsNoTracking()
            .Where(point => point.At >= (before.Max(other => (DateTimeOffset?)other.At) ?? period.From)
                && point.At <= (after.Min(other => (DateTimeOffset?)other.At) ?? period.To))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);
    }

    public IQueryable<HarbourClosure> ClosuresDuring(Period period) =>
        db.Closures
            .Where(closure => closure.From < period.To && closure.To > period.From)
            .OrderBy(closure => closure.From)
            .ThenBy(closure => closure.Id);

    /// <summary>The planned calls whose stay overlaps the period, transits not included.</summary>
    public IQueryable<ShipCall> PlannedStaysDuring(Period period) =>
        db.Calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < period.To
            && call.PlannedArrival.Value.AddMinutes(call.StayMinutes) > period.From);

    /// <summary>The longest time any version of the rules gives a transit.</summary>
    public static TimeSpan LongestTransit(IEnumerable<HarbourRules> rules) => rules.Max(version => version.Transit);
}

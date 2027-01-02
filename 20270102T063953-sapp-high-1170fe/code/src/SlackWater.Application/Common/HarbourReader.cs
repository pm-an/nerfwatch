using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

/// <summary>Reads the part of the harbour that matters for a period.</summary>
internal sealed class HarbourReader(IHarbourStore store)
{
    public IQueryable<ShipCall> CallsToPlan =>
        store.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    /// <summary>Everything that can influence a stay within the period.</summary>
    public async Task<HarbourState> ReadAsync(Period period, CancellationToken cancellationToken)
    {
        var rules = await store.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var surroundings = Widen(period, rules);
        var planned = await PlannedCallsNear(surroundings, rules)
            .Select(call => new { call.PublicId, call.PlannedBerth, call.PlannedArrival, call.StayMinutes })
            .ToListAsync(cancellationToken);
        return new HarbourState(
            await store.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await ReadTidesAsync(surroundings, cancellationToken),
            rules,
            await ClosuresDuring(surroundings).Select(closure => new Closure(closure.From, closure.To, closure.Reason)).ToListAsync(cancellationToken),
            [.. planned.Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))]);
    }

    /// <summary>Planned calls that may use the harbour in the period. The domain decides about the edges.</summary>
    public IQueryable<ShipCall> PlannedCallsNear(Period period, IReadOnlyList<HarbourRules> rules)
    {
        var (from, to) = Widen(period, rules);
        return store.Calls.Where(call =>
            call.Status == CallStatus.Planned
            && call.PlannedArrival < to
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from);
    }

    public IQueryable<HarbourClosure> ClosuresDuring(Period period) =>
        store.Closures.Where(closure => closure.From < period.To && closure.To > period.From).OrderBy(closure => closure.From);

    /// <summary>The tide points in the period and the nearest one on each side.</summary>
    public Task<List<TidePoint>> ReadTidesAsync(Period period, CancellationToken cancellationToken)
    {
        var points = store.TidePoints.AsNoTracking();
        return points
            .Where(point =>
                point.At >= (points.Where(other => other.At < period.From).Max(other => (DateTimeOffset?)other.At) ?? period.From)
                && point.At <= (points.Where(other => other.At >= period.To).Min(other => (DateTimeOffset?)other.At) ?? period.To))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);
    }

    /// <summary>The transit and the turnaround depend on the rules at each arrival, so the longest ones widen the period.</summary>
    private static Period Widen(Period period, IReadOnlyList<HarbourRules> rules)
    {
        var margin = rules.Max(version => version.Transit + version.Turnaround);
        return new Period(period.From.Shift(-margin), period.To.Shift(margin));
    }
}

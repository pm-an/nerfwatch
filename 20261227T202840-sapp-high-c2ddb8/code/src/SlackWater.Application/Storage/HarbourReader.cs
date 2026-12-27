using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>Reads the part of the harbour that can matter to visits in a period.</summary>
internal sealed class HarbourReader(ISlackWaterDb db)
{
    /// <summary>The harbour around visits that arrive between two moments and stay at most the given time.</summary>
    public async Task<HarbourState> StateAsync(
        DateTimeOffset firstArrival, DateTimeOffset lastArrival, TimeSpan longestStay, CancellationToken cancellationToken)
    {
        var rules = await RulesAsync(cancellationToken);
        var margin = Margin(rules);
        var from = Shift(firstArrival, -margin);
        var to = Shift(lastArrival, longestStay + margin);
        var stays = await PlannedAround(from, to, rules)
            .AsNoTracking()
            .Select(call => new { call.PublicId, call.PlannedBerth, call.PlannedArrival, call.StayMinutes })
            .ToListAsync(cancellationToken);
        return new HarbourState(
            await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
            await TidesAround(from, to).ToListAsync(cancellationToken),
            rules,
            await ClosuresIn(from, to)
                .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            [
                .. stays.Select(stay => new PlannedStay(
                    stay.PublicId, stay.PlannedBerth!, stay.PlannedArrival!.Value, TimeSpan.FromMinutes(stay.StayMinutes))),
            ]);
    }

    public Task<List<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        db.HarbourRules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>
    /// The planned calls that can be in the harbour in a period. The transit time depends on the arrival,
    /// so the database allows for the longest one and the domain has the last word.
    /// </summary>
    public IQueryable<ShipCall> PlannedAround(DateTimeOffset from, DateTimeOffset to, IReadOnlyList<HarbourRules> rules)
    {
        var margin = Margin(rules);
        var first = Shift(from, -margin);
        var last = Shift(to, margin);
        return db.Calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival <= last
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) >= first);
    }

    public IQueryable<HarbourClosure> ClosuresIn(DateTimeOffset from, DateTimeOffset to) =>
        db.Closures.AsNoTracking().Where(closure => closure.From < to && closure.To > from).OrderBy(closure => closure.From);

    /// <summary>The tide points in a period and the nearest one on each side.</summary>
    public IQueryable<TidePoint> TidesAround(DateTimeOffset from, DateTimeOffset to) =>
        db.TidePoints
            .AsNoTracking()
            .Where(point =>
                point.At >= (db.TidePoints.Where(other => other.At < from).Max(other => (DateTimeOffset?)other.At) ?? from)
                && point.At <= (db.TidePoints.Where(other => other.At >= to).Min(other => (DateTimeOffset?)other.At) ?? to))
            .OrderBy(point => point.At);

    private static TimeSpan Margin(IReadOnlyList<HarbourRules> rules) =>
        rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround);

    private static DateTimeOffset Shift(DateTimeOffset moment, TimeSpan by) =>
        new(Math.Clamp(moment.UtcTicks + by.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.Zero);
}

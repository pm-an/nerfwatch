using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Harbours;

/// <summary>Reads the part of the harbour that matters for a stretch of time.</summary>
public sealed class HarbourReader(ISlackWaterDb db)
{
    public async Task<IReadOnlyList<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        await db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Berth>> BerthsAsync(CancellationToken cancellationToken) =>
        await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);

    /// <summary>The tide points in the period and the nearest one on each side.</summary>
    public async Task<IReadOnlyList<TidePoint>> TidesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var tides = db.TidePoints.AsNoTracking();
        return await tides.Where(point => point.At < from).OrderByDescending(point => point.At).Take(1)
            .Concat(tides.Where(point => point.At >= from && point.At < to))
            .Concat(tides.Where(point => point.At >= to).OrderBy(point => point.At).Take(1))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);
    }

    public IQueryable<HarbourClosure> ClosuresDuring(DateTimeOffset from, DateTimeOffset to) =>
        db.Closures.Where(closure => closure.From < to && closure.To > from).OrderBy(closure => closure.From);

    /// <summary>
    /// The planned calls that may use the channel in the period. The longest transit of all rule versions counts here;
    /// which version applies to a call is for the domain to say.
    /// </summary>
    public IQueryable<ShipCall> PlannedNear(DateTimeOffset from, DateTimeOffset to, IReadOnlyList<HarbourRules> rules)
    {
        var margin = rules.Max(version => version.Transit).TotalMinutes;
        return db.Calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival!.Value.AddMinutes(-margin) < to
            && call.PlannedArrival.Value.AddMinutes(call.StayMinutes + margin) > from);
    }

    /// <summary>Everything that decides about visits that arrive between two moments and stay no longer than given.</summary>
    public async Task<HarbourState> StateForArrivalsAsync(
        DateTimeOffset first,
        DateTimeOffset last,
        TimeSpan longestStay,
        CancellationToken cancellationToken)
    {
        var rules = await RulesAsync(cancellationToken);
        var margin = rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround);
        var from = Shift(first, -margin);
        var to = Shift(last, longestStay + margin);
        var closures = await ClosuresDuring(from, to)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await PlannedNear(from, to, rules)
            .OrderBy(call => call.Id)
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        return new HarbourState(
            await BerthsAsync(cancellationToken),
            await TidesAsync(from, to, cancellationToken),
            rules,
            closures,
            stays);
    }

    /// <summary>Moves a time, but not past the first or last moment of the calendar.</summary>
    private static DateTimeOffset Shift(DateTimeOffset time, TimeSpan by)
    {
        var ticks = Math.Clamp(time.UtcTicks + by.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks);
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}

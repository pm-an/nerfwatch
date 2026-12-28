using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

/// <summary>Reads the part of the harbour that matters for a period.</summary>
public sealed class HarbourReader(ISlackWaterDb db)
{
    public Task<List<Berth>> BerthsAsync(CancellationToken cancellationToken) =>
        db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);

    public Task<List<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>The tide points in the period and the nearest one on each side of it.</summary>
    public Task<List<TidePoint>> TidesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var tides = db.Tides.AsNoTracking();
        return tides.Where(point => point.At >= from && point.At <= to)
            .Concat(tides.Where(point => point.At < from).OrderByDescending(point => point.At).Take(1))
            .Concat(tides.Where(point => point.At > to).OrderBy(point => point.At).Take(1))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);
    }

    public Task<List<ClosureRecord>> ClosuresAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .ToListAsync(cancellationToken);

    /// <summary>Planned calls whose stay comes within <paramref name="margin"/> of the period.</summary>
    public IQueryable<ShipCall> PlannedNear(DateTimeOffset from, DateTimeOffset to, TimeSpan margin)
    {
        var start = from.Shift(-margin);
        var end = to.Shift(margin);
        return db.Calls.Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < end
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > start);
    }

    public static PlannedStay Stay(Guid callId, string berth, DateTimeOffset arrival, int stayMinutes) =>
        new(callId, berth, arrival, TimeSpan.FromMinutes(stayMinutes));

    /// <summary>The longest time a stay reaches beyond its own start and end.</summary>
    public static TimeSpan Reach(IReadOnlyList<HarbourRules> rules) =>
        rules.Max(version => version.Transit > version.Turnaround ? version.Transit : version.Turnaround);

    /// <summary>Everything the rules need to judge visits that lie within the period, transits aside.</summary>
    public async Task<HarbourState> StateAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var berths = await BerthsAsync(cancellationToken);
        var rules = await RulesAsync(cancellationToken);
        var reach = Reach(rules);
        var tides = await TidesAsync(from.Shift(-reach), to.Shift(reach), cancellationToken);
        var closures = await ClosuresAsync(from.Shift(-reach), to.Shift(reach), cancellationToken);
        var planned = await PlannedNear(from, to, reach + reach)
            .OrderBy(call => call.PlannedArrival)
            .ThenBy(call => call.PublicId)
            .Select(call => new { call.PublicId, call.PlannedBerth, call.PlannedArrival, call.StayMinutes })
            .ToListAsync(cancellationToken);

        return new HarbourState(
            berths,
            tides,
            rules,
            [.. closures.Select(closure => new Closure(closure.From, closure.To, closure.Reason))],
            [.. planned.Select(call => Stay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.StayMinutes))]);
    }
}

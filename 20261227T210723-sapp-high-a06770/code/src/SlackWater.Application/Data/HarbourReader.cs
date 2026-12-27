using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>The queries that more than one use case asks of the harbour.</summary>
public sealed class HarbourReader(IHarbourDb db)
{
    public Task<List<Berth>> BerthsAsync(CancellationToken cancellationToken) =>
        db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);

    public Task<List<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    public IQueryable<ClosureEntry> ClosuresWithin(TimeWindow window) =>
        db.Closures.AsNoTracking()
            .Where(closure => closure.From < window.To && closure.To > window.From)
            .OrderBy(closure => closure.From);

    /// <summary>The points in the window and the nearest one on each side of it.</summary>
    public Task<List<TidePoint>> TidesAsync(TimeWindow window, CancellationToken cancellationToken)
    {
        var tides = db.Tides.AsNoTracking();
        return tides.Where(tide => tide.At < window.From).OrderByDescending(tide => tide.At).Take(1)
            .Concat(tides.Where(tide => tide.At >= window.From && tide.At <= window.To))
            .Concat(tides.Where(tide => tide.At > window.To).OrderBy(tide => tide.At).Take(1))
            .OrderBy(tide => tide.At)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Planned calls whose visit, both transits included, overlaps the window.</summary>
    public IQueryable<ShipCall> PlannedWithin(TimeWindow window, IReadOnlyList<HarbourRules> rules)
    {
        var firstTransit = rules[0].Transit;
        return db.Calls
            .Where(call => call.Status == CallStatus.Planned)
            .Select(call => new
            {
                Call = call,
                Transit = db.Rules.Where(version => version.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(version => version.ValidFrom)
                    .Select(version => (TimeSpan?)version.Transit)
                    .FirstOrDefault() ?? firstTransit,
            })
            .Where(planned => planned.Call.PlannedArrival!.Value - planned.Transit < window.To
                && planned.Call.PlannedArrival!.Value.AddMinutes(planned.Call.StayMinutes) + planned.Transit > window.From)
            .Select(planned => planned.Call);
    }

    /// <summary>Everything that decides whether visits that start and end within these spans can be planned.</summary>
    public async Task<HarbourState> StateAsync(
        IEnumerable<(DateTimeOffset Start, TimeSpan Length)> spans, CancellationToken cancellationToken)
    {
        var rules = await RulesAsync(cancellationToken);
        var window = TimeWindow.Around(spans, rules.Max(version => version.Transit + version.Turnaround));
        var closures = await ClosuresWithin(window)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var planned = await PlannedWithin(window, rules).AsNoTracking()
            .OrderBy(call => call.PlannedArrival)
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        return new(
            await BerthsAsync(cancellationToken),
            await TidesAsync(window, cancellationToken),
            rules,
            closures,
            planned);
    }
}

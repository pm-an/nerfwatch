using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

public sealed class HarbourReader(IHarbourDb db)
{
    /// <summary>Everything that can matter to visits which arrive and leave within the period.</summary>
    public async Task<HarbourState> ReadAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);

        // Another stay matters when its transits or turnaround can reach into the transits of these visits.
        var margin = (2 * rules.LongestTransit()) + rules.Max(version => version.Turnaround);
        var start = HarbourTimes.Shift(from, -margin);
        var end = HarbourTimes.Shift(to, margin);

        var tides = await db.TidesAround(start, end).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < end && closure.To > start)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var planned = await db.Calls.AsNoTracking().PlannedBetween(start, end).ToListAsync(cancellationToken);

        return new HarbourState(berths, tides, rules, closures, [.. planned.Select(call => call.ToPlannedStay())]);
    }
}

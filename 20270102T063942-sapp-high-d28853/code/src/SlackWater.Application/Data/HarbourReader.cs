using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>Reads the part of the harbour that can matter to visits between two moments.</summary>
public sealed class HarbourReader(ISlackWaterDb db)
{
    public async Task<HarbourState> ReadAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var margin = Margin(rules);
        var first = from.Shift(-margin);
        var last = to.Shift(margin);

        var tides = await db.Tides.AsNoTracking().Around(first, last).ToListAsync(cancellationToken);
        var closures = await db.Closures
            .Where(closure => closure.From < last && closure.To > first)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await db.Calls
            .PlannedWithin(first, last)
            .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))
            .ToListAsync(cancellationToken);

        return new HarbourState(berths, tides, rules, closures, stays);
    }

    /// <summary>How far beyond its own stay a visit can reach another one.</summary>
    public static TimeSpan Margin(IReadOnlyCollection<HarbourRules> rules) =>
        rules.Max(rule => rule.Transit) + rules.Max(rule => rule.Transit) + rules.Max(rule => rule.Turnaround);
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>Reads as much of the harbour as the rules need to judge stays within a period.</summary>
public sealed class HarbourReader(IHarbourDb db)
{
    public async Task<HarbourState> ReadAsync(Period stays, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.InOrderAsync(cancellationToken);
        var visits = stays.WidenedBy(rules.LongestTransit());
        var otherStays = visits.WidenedBy(rules.LongestTransit() + rules.Max(version => version.Turnaround));
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var tides = await db.TidePoints.AsNoTracking().Around(visits).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking().Overlapping(visits).ToListAsync(cancellationToken);
        var planned = await db.Calls.AsNoTracking().PlannedDuring(otherStays)
            .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        return new HarbourState(berths, tides, rules, [.. closures.Select(closure => closure.ToClosure())], planned);
    }
}

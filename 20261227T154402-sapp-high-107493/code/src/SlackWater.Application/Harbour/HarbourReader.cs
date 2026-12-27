using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Harbour;

public sealed class HarbourReader(ISlackWaterDb db)
{
    /// <summary>Everything that can matter to visits between the first arrival and the last departure.</summary>
    public async Task<HarbourState> ReadAsync(
        DateTimeOffset firstArrival,
        DateTimeOffset lastDeparture,
        CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var margin = (2 * rules.Max(version => version.Transit)) + rules.Max(version => version.Turnaround);
        var from = firstArrival.Shift(-margin);
        var to = lastDeparture.Shift(margin);

        var tides = await db.TidesAroundAsync(from, to, cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .ToListAsync(cancellationToken);
        var stays = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned
                && call.PlannedArrival < to
                && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from)
            .Select(call => new { call.PublicId, call.PlannedBerth, call.PlannedArrival, call.StayMinutes })
            .ToListAsync(cancellationToken);

        return new HarbourState(
            berths,
            tides,
            rules,
            [.. closures.Select(closure => closure.ToClosure())],
            [.. stays.Select(stay => new PlannedStay(
                stay.PublicId,
                stay.PlannedBerth!,
                stay.PlannedArrival!.Value,
                TimeSpan.FromMinutes(stay.StayMinutes)))]);
    }
}

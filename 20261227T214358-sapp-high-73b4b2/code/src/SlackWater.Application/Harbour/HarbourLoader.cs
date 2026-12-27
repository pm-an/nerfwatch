using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

public sealed class HarbourLoader(IHarbourDbContext db)
{
    /// <summary>Everything that can matter to visits from the first arrival to the last departure.</summary>
    /// <param name="firstArrival">The earliest arrival to be judged.</param>
    /// <param name="lastDeparture">The latest departure to be judged.</param>
    /// <param name="replaced">Calls whose stored plan is to be left out.</param>
    /// <param name="cancellationToken">Cancels the queries.</param>
    public async Task<HarbourState> LoadAsync(
        DateTimeOffset firstArrival,
        DateTimeOffset lastDeparture,
        IReadOnlyCollection<Guid> replaced,
        CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToRules().ToListAsync(cancellationToken);
        var margin = (2 * rules.Max(version => version.Transit)) + rules.Max(version => version.Turnaround);
        var from = Instants.Add(firstArrival, -margin);
        var to = Instants.Add(lastDeparture, margin);

        var berths = await db.Berths.AsNoTracking().ToBerths().ToListAsync(cancellationToken);
        var tides = await db.Tides.AsNoTracking().Around(from, to).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned
                && !replaced.Contains(call.PublicId)
                && call.PlannedArrival < to
                && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from)
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);

        return new HarbourState(berths, tides, rules, closures, stays);
    }
}

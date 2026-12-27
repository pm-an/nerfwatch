using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Storage;

/// <summary>Reads the harbour in the form in which the rules want it.</summary>
public sealed class HarbourReader(IHarbourDb db)
{
    public async Task<HarbourState> ReadAsync(CancellationToken cancellationToken) => new(
        await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
        await db.Tides.AsNoTracking().ToListAsync(cancellationToken),
        await db.Rules.AsNoTracking().ToListAsync(cancellationToken),
        await db.Closures.AsNoTracking()
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken),
        await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned)
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken));
}

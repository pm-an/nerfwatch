using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

internal static class HarbourDbExtensions
{
    /// <summary>Adds the history line and the outbox message of a change, to be saved together with it.</summary>
    public static void Record(this IHarbourDb db, CallEvent change)
    {
        db.CallEvents.Add(change);
        db.OutboxMessages.Add(new OutboxMessage
        {
            CallId = change.Call.PublicId,
            Revision = change.Call.Revision,
            Kind = change.Kind,
            Details = change.Details,
            At = change.At,
        });
    }

    public static async Task<HarbourState> ReadStateAsync(this IHarbourDb db, CancellationToken cancellationToken) => new(
        await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
        await db.TidePoints.AsNoTracking().ToListAsync(cancellationToken),
        await db.Rules.AsNoTracking().ToListAsync(cancellationToken),
        await db.Closures.Select(closure => new Closure(closure.From, closure.To, closure.Reason)).ToListAsync(cancellationToken),
        await db.Calls
            .Where(call => call.Status == CallStatus.Planned)
            .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))
            .ToListAsync(cancellationToken));
}

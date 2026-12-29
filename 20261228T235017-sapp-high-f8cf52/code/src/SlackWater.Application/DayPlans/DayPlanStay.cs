using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal static class KnownBerths
{
    // Compared in memory, because a code sent by a client may hold what the database cannot take.
    public static async Task<bool> AreKnownBerthsAsync(
        this IHarbourDb db, IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        var known = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        return codes.All(known.Contains);
    }
}

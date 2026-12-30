using Microsoft.EntityFrameworkCore;

namespace SlackWater.Application.DayPlans;

internal static class BerthCodes
{
    /// <summary>Compared in memory: a code from a request may hold characters the database refuses.</summary>
    public static Task<List<string>> BerthCodesAsync(this ISlackWaterDb db, CancellationToken cancellationToken) =>
        db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
}

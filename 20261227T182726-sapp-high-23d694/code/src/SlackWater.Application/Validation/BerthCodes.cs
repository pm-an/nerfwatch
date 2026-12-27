using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;

namespace SlackWater.Application.Validation;

internal static class BerthCodes
{
    /// <summary>Compares in memory, because a code from a request can hold characters that the database refuses.</summary>
    public static async Task<bool> HasBerthsAsync(this IHarbourDb db, IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        var known = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        return codes.All(known.Contains);
    }
}

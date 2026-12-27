using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

internal static class TideQueries
{
    /// <summary>The points in the period plus the nearest one on each side.</summary>
    public static Task<List<TidePoint>> TidesAroundAsync(
        this ISlackWaterDb db,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var before = db.Tides.Where(point => point.At < from).OrderByDescending(point => point.At).Take(1);
        var within = db.Tides.Where(point => point.At >= from && point.At <= to);
        var after = db.Tides.Where(point => point.At > to).OrderBy(point => point.At).Take(1);
        return before.Concat(within).Concat(after).OrderBy(point => point.At).AsNoTracking()
            .ToListAsync(cancellationToken);
    }
}

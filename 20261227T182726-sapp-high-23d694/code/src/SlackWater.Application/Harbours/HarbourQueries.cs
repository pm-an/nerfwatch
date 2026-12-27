using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

internal static class HarbourQueries
{
    public static IQueryable<HarbourClosure> Overlapping(this IQueryable<HarbourClosure> closures, DateTimeOffset from, DateTimeOffset to) =>
        closures.Where(closure => closure.From < to && from < closure.To);

    /// <summary>The tide points in a period with the nearest one on each side, so that the height is known throughout.</summary>
    public static IQueryable<TidePoint> Around(this IQueryable<TidePoint> tides, DateTimeOffset from, DateTimeOffset to) =>
        tides
            .Where(tide => tide.At >= (tides.Where(before => before.At < from).Max(before => (DateTimeOffset?)before.At) ?? from)
                && tide.At <= (tides.Where(after => after.At >= to).Min(after => (DateTimeOffset?)after.At) ?? to))
            .OrderBy(tide => tide.At);
}

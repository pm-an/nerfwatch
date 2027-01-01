using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

internal static class HarbourQueries
{
    /// <summary>The points in the period and the nearest one on each side.</summary>
    public static IQueryable<TidePoint> Around(this IQueryable<TidePoint> points, Period period) => points
        .Where(point => point.At >= (points.Where(other => other.At < period.From).Max(other => (DateTimeOffset?)other.At) ?? period.From))
        .Where(point => point.At <= (points.Where(other => other.At >= period.To).Min(other => (DateTimeOffset?)other.At) ?? period.To))
        .OrderBy(point => point.At);

    public static IQueryable<AnnouncedClosure> Overlapping(this IQueryable<AnnouncedClosure> closures, Period period) => closures
        .Where(closure => closure.From < period.To && closure.To > period.From)
        .OrderBy(closure => closure.From);

    /// <summary>Planned calls that are at their berth during the period.</summary>
    public static IQueryable<ShipCall> PlannedDuring(this IQueryable<ShipCall> calls, Period period) => calls
        .Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < period.To
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > period.From);

    public static IQueryable<ShipCall> ToBePlanned(this IQueryable<ShipCall> calls) => calls
        .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
        .OrderBy(call => call.RequestedArrival)
        .ThenBy(call => call.Id);

    public static Task<List<HarbourRules>> InOrderAsync(this IQueryable<HarbourRules> rules, CancellationToken cancellationToken) =>
        rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);

    public static TimeSpan LongestTransit(this IEnumerable<HarbourRules> rules) => rules.Max(version => version.Transit);
}

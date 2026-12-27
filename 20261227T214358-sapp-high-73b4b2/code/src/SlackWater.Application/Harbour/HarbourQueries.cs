using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

internal static class HarbourQueries
{
    /// <summary>The tide points in a period and the nearest one on each side of it.</summary>
    public static IQueryable<TidePoint> Around(this IQueryable<TideEntity> tides, DateTimeOffset from, DateTimeOffset to) =>
        tides
            .Where(tide =>
                tide.At >= (tides.Where(other => other.At < from).Max(other => (DateTimeOffset?)other.At) ?? from)
                && tide.At <= (tides.Where(other => other.At >= to).Min(other => (DateTimeOffset?)other.At) ?? to))
            .OrderBy(tide => tide.At)
            .Select(tide => new TidePoint(tide.At, tide.Height));

    /// <summary>The calls that wait for a plan or for a new one.</summary>
    public static IQueryable<ShipCall> AwaitingPlan(this IQueryable<ShipCall> calls) =>
        calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    /// <summary>Planned calls whose visit, both transits included, overlaps a period.</summary>
    public static IQueryable<ShipCall> PlannedDuring(
        this IQueryable<ShipCall> calls,
        IQueryable<RulesEntity> rules,
        DateTimeOffset firstVersion,
        DateTimeOffset from,
        DateTimeOffset to) =>
        calls.Where(call => call.Status == CallStatus.Planned && rules
            .Where(version => version.ValidFrom <= call.PlannedArrival || version.ValidFrom == firstVersion)
            .OrderByDescending(version => version.ValidFrom)
            .Take(1)
            .Any(version =>
                call.PlannedArrival!.Value.AddMinutes(-version.TransitMinutes) < to
                && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes + version.TransitMinutes) > from));

    public static IQueryable<HarbourRules> ToRules(this IQueryable<RulesEntity> rules) =>
        rules.OrderBy(version => version.ValidFrom).Select(version => new HarbourRules(
            version.ValidFrom,
            version.ChannelDepth,
            version.UnderKeelClearance,
            version.BerthClearance,
            TimeSpan.FromMinutes(version.TurnaroundMinutes),
            TimeSpan.FromMinutes(version.TransitMinutes)));

    public static IQueryable<Berth> ToBerths(this IQueryable<BerthEntity> berths) =>
        berths.OrderBy(berth => berth.Code).Select(berth => new Berth(berth.Code, berth.Length, berth.Depth, berth.HasShorePower));
}

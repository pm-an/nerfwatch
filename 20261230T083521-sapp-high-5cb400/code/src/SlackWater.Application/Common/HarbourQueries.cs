using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

internal static class HarbourQueries
{
    /// <summary>The tide points in a period and the nearest one on each side.</summary>
    public static Task<List<TidePoint>> TidesAroundAsync(
        this ISlackWaterDb db, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var before = db.Tides.Where(tide => tide.At < from).OrderByDescending(tide => tide.At).Take(1);
        var inside = db.Tides.Where(tide => tide.At >= from && tide.At <= to);
        var after = db.Tides.Where(tide => tide.At > to).OrderBy(tide => tide.At).Take(1);
        return before.Concat(inside).Concat(after).AsNoTracking().OrderBy(tide => tide.At).ToListAsync(cancellationToken);
    }

    public static IQueryable<HarbourClosure> ClosuresOverlapping(this ISlackWaterDb db, DateTimeOffset from, DateTimeOffset to) =>
        db.Closures.AsNoTracking().Where(closure => closure.From < to && closure.To > from).OrderBy(closure => closure.From);

    public static IQueryable<ShipCall> PlannedBetween(this IQueryable<ShipCall> calls, DateTimeOffset from, DateTimeOffset to) =>
        calls.Where(call => call.Status == CallStatus.Planned && call.VisitStart < to && call.VisitEnd > from);

    /// <summary>Everything that can matter for ships that are in the harbour between two moments.</summary>
    public static async Task<HarbourState> LoadHarbourAsync(
        this ISlackWaterDb db, DateTimeOffset firstArrival, DateTimeOffset lastDeparture, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var margin = rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround);
        var from = HarbourCalendar.Shift(firstArrival, -margin);
        var to = HarbourCalendar.Shift(lastDeparture, margin);

        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var tides = await db.TidesAroundAsync(from, to, cancellationToken);
        var closures = await db.ClosuresOverlapping(from, to).ToListAsync(cancellationToken);
        var planned = await db.Calls.AsNoTracking().PlannedBetween(from, to).OrderBy(call => call.Id).ToListAsync(cancellationToken);

        return new HarbourState(
            berths,
            tides,
            rules,
            [.. closures.Select(closure => closure.ToClosure())],
            [.. planned.Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay))]);
    }

    /// <summary>The harbour as far as a suggestion or a day plan for these visits can reach.</summary>
    public static Task<HarbourState> LoadHarbourForAsync(
        this ISlackWaterDb db, IReadOnlyCollection<Visit> visits, CancellationToken cancellationToken) =>
        db.LoadHarbourAsync(
            visits.Min(visit => visit.RequestedArrival),
            visits.Max(visit => HarbourCalendar.Shift(visit.RequestedArrival, visit.Stay + TimeSpan.FromHours(48))),
            cancellationToken);
}

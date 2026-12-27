using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

internal static class HarbourQueries
{
    public static readonly Expression<Func<ShipCall, Visit>> ToVisit = call => new Visit(
        call.PublicId,
        call.Length,
        call.Draught,
        call.NeedsShorePower,
        call.RequestedArrival,
        TimeSpan.FromMinutes(call.StayMinutes));

    private static readonly Expression<Func<ShipCall, PlannedStay>> ToPlannedStay = call => new PlannedStay(
        call.PublicId,
        call.PlannedBerth!,
        call.PlannedArrival!.Value,
        TimeSpan.FromMinutes(call.StayMinutes));

    private static readonly Func<ShipCall, Visit> VisitOf = ToVisit.Compile();
    private static readonly Func<ShipCall, PlannedStay> PlannedStayOf = ToPlannedStay.Compile();

    public static Visit Visit(this ShipCall call) => VisitOf(call);

    public static PlannedStay PlannedStay(this ShipCall call) => PlannedStayOf(call);

    public static IQueryable<ShipCall> Planned(this IQueryable<ShipCall> calls) => calls.Where(call => call.Status == CallStatus.Planned);

    public static IQueryable<ShipCall> ToPlan(this IQueryable<ShipCall> calls) =>
        calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);

    /// <summary>Planned calls whose visit, both transits included, overlaps the period.</summary>
    public static IQueryable<ShipCall> PlannedIn(this IHarbourDb db, DateTimeOffset start, DateTimeOffset end) =>
        from call in db.Calls.Planned()
        let transit = db.Rules
            .Where(rules => rules.ValidFrom <= call.PlannedArrival)
            .OrderByDescending(rules => rules.ValidFrom)
            .Select(rules => rules.Transit)
            .First()
        where call.PlannedArrival - transit < end && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) + transit > start
        select call;

    /// <summary>Compares in memory: PostgreSQL refuses a query with a text it cannot store, such as one with a null character.</summary>
    public static async Task<bool> HasBerthsAsync(this IHarbourDb db, IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        var known = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        return codes.All(known.Contains);
    }

    public static async Task<HarbourState> LoadHarbourAsync(this IHarbourDb db, CancellationToken cancellationToken) => new(
        await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
        await db.Tides.AsNoTracking().ToListAsync(cancellationToken),
        await db.Rules.AsNoTracking().ToListAsync(cancellationToken),
        await db.Closures.Select(closure => new Closure(closure.From, closure.To, closure.Reason)).ToListAsync(cancellationToken),
        await db.Calls.Planned().Select(ToPlannedStay).ToListAsync(cancellationToken));
}

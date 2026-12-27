using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlanning;

public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class GetDayPlanHandler(IHarbourDbContext db, HarbourLoader harbour, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var calls = await db.Calls.AsNoTracking()
            .AwaitingPlan()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var lastDeparture = calls.Max(call => Instants.Add(call.RequestedArrival, ArrivalGrid.Horizon + call.Stay));
        var state = await harbour.LoadAsync(calls[0].RequestedArrival, lastDeparture, [], cancellationToken);
        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var stays = planner.Plan(state, dayCalls);

        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Select(call => call.PublicId).Where(id => !planned.Contains(id))],
            DayPlanCost.Of(dayCalls, stays));
    }
}

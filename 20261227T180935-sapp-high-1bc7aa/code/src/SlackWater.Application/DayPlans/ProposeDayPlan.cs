using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(IHarbourDb db, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var state = await db.ReadStateAsync(cancellationToken);
        var waiting = await db.Calls.AsNoTracking()
            .WithoutPlan()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        DayCall[] calls = [.. waiting.Select(call => new DayCall(call.ToVisit(), call.Priority))];

        var plan = planner.Plan(state, calls);
        var revisions = waiting.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. plan.OrderBy(stay => stay.Arrival).Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. waiting.Select(call => call.PublicId).Except(plan.Select(stay => stay.CallId))],
            DayPlanCost.Of(calls, plan));
    }
}

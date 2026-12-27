using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans.ProposeDayPlan;

internal sealed class ProposeDayPlanHandler(IHarbourDb db, IDayPlanner planner) : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var waiting = await db.Calls.AsNoTracking().ToPlan().OrderBy(call => call.Id).ToListAsync(cancellationToken);
        var calls = waiting.Select(call => new DayCall(call.Visit(), call.Priority)).ToArray();
        var plan = planner.Plan(await db.LoadHarbourAsync(cancellationToken), calls);

        var revisions = waiting.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = plan.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. plan.OrderBy(stay => stay.Arrival).Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. waiting.Select(call => call.PublicId).Where(id => !planned.Contains(id))],
            DayPlanCost.Of(calls, plan));
    }
}

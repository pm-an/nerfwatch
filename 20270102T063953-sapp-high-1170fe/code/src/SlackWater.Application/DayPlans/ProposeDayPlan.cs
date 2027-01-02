using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(HarbourReader harbour, IDayPlanner planner)
    : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Outcome<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var open = await harbour.CallsToPlan
            .AsNoTracking()
            .OrderBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        List<DayCall> calls = [.. open.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var state = await harbour.ReadAsync(PlanningWindow.Of([.. calls.Select(call => call.Visit)]), cancellationToken);
        var plan = planner.Plan(state, calls);
        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. plan
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Except(plan.Select(stay => stay.CallId))],
            DayPlanCost.Of(calls, plan));
    }
}

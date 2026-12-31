using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(IHarbourDb db, IDayPlanner planner) : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var calls = await db.ToBePlanned().AsNoTracking().OrderBy(call => call.Id).ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var periods = dayCalls.Select(call => SearchGrid.StaysOf(call.Visit)).ToList();
        var state = await db.ReadStateAsync(new Period(periods.Min(period => period.From), periods.Max(period => period.To)), cancellationToken);
        var plan = planner.Plan(state, dayCalls);

        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. plan
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Select(call => call.PublicId).Except(plan.Select(stay => stay.CallId))],
            DayPlanCost.Of(dayCalls, plan));
    }
}

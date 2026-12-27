using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(HarbourReader reader, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var open = await reader.OpenCalls().AsNoTracking().ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var calls = open.ConvertAll(call => new DayCall(call.Visit, call.Priority));
        var possible = calls.ConvertAll(call => ArrivalSearch.PossibleStays(call.Visit));
        var period = new Period(possible.Min(stays => stays.From), possible.Max(stays => stays.To));
        var state = await reader.ReadStateAsync(period, cancellationToken);

        var plan = planner.Plan(state, calls);
        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. plan.OrderBy(stay => stay.Arrival).Select(stay =>
                new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Except(plan.Select(stay => stay.CallId))],
            DayPlanCost.Of(calls, plan));
    }
}

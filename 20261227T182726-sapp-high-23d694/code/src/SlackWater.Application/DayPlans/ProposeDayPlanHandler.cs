using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

internal sealed class ProposeDayPlanHandler(IHarbourDb db, HarbourReader harbour, IDayPlanner planner)
    : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.Id)
            .Select(call => new { Call = new DayCall(call.ToVisit(), call.Priority), call.Revision })
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var calls = open.Select(entry => entry.Call).ToList();
        var state = await harbour.ReadForSlotsAsync([.. calls.Select(call => call.Visit)], cancellationToken);
        var plan = planner.Plan(state, calls);

        var revisions = open.ToDictionary(entry => entry.Call.Visit.CallId, entry => entry.Revision);
        var placed = plan.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. plan.OrderBy(stay => stay.Arrival).Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Where(id => !placed.Contains(id))],
            DayPlanCost.Of(calls, plan));
    }
}

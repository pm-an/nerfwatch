using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(IHarbourStore store, HarbourReader reader, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var calls = await store.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var first = calls.Min(call => call.RequestedArrival);
        var last = calls.Max(call => call.RequestedArrival.Shift(PlanningGrid.Horizon + call.Stay));
        var state = await reader.StateAsync(first, last, cancellationToken);
        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var stays = planner.Plan(state, dayCalls);

        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)Math.Min(DayPlanCost.Of(dayCalls, stays), int.MaxValue));
    }
}

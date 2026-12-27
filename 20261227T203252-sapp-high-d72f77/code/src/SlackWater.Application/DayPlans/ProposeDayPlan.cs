using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(ProposeDayPlanQuery query, CancellationToken cancellationToken)
    {
        var calls = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var state = await harbour.ReadAsync(
            calls.Min(call => call.RequestedArrival),
            calls.Max(call => call.RequestedArrival).Shift(ArrivalGrid.Horizon),
            calls.Max(call => call.Stay),
            [],
            cancellationToken);
        var waiting = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToArray();
        var stays = planner.Plan(state, waiting);
        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.OrderBy(stay => stay.Arrival).Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Where(call => !placed.Contains(call.PublicId)).Select(call => call.PublicId)],
            (int)Math.Min(DayPlanCost.Of(waiting, stays), int.MaxValue));
    }
}

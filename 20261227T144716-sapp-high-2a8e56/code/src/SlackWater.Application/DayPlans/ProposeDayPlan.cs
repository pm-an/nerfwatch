using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(ISlackWaterDb db, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var calls = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var latestEnd = calls.Max(call => call.RequestedArrival.Shift(PlanningHorizon.Length + call.Stay));
        var harbour = await db.LoadHarbourAsync(calls[0].RequestedArrival, latestEnd, cancellationToken);
        DayCall[] dayCalls = [.. calls.Select(call => call.ToDayCall())];
        var stays = planner.Plan(harbour, dayCalls);

        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. stays.OrderBy(stay => stay.Arrival).Select(stay =>
                new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Except(stays.Select(stay => stay.CallId))],
            (int)DayPlanCost.Of(dayCalls, stays));
    }
}

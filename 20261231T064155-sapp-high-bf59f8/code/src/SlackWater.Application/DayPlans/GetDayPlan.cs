using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed class GetDayPlanHandler(IHarbourDb db, HarbourReader harbour, IDayPlanner planner)
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery query, CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var latestDeparture = open.Max(call => HarbourTimes.Shift(call.RequestedArrival, VisitPlanner.Horizon + call.Stay));
        var state = await harbour.ReadAsync(open[0].RequestedArrival, latestDeparture, cancellationToken);
        DayCall[] calls = [.. open.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var stays = planner.Plan(state, calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. open.Where(call => !placed.Contains(call.PublicId)).Select(call => call.PublicId)],
            (int)Math.Min(DayPlanCost.Of(calls, stays), int.MaxValue));
    }
}

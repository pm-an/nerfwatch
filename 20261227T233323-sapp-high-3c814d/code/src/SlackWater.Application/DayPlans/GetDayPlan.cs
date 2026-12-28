using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class GetDayPlanHandler(ISlackWaterDb db, HarbourReader reader, IDayPlanner planner)
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery query, CancellationToken cancellationToken)
    {
        var calls = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        DayCall[] wanted = [.. calls.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var from = wanted.Min(call => call.Visit.RequestedArrival);
        var to = wanted.Max(call => call.Visit.RequestedArrival.Shift(ArrivalSteps.Horizon + call.Visit.Stay));
        var stays = planner.Plan(await reader.StateAsync(from, to, cancellationToken), wanted);

        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)Math.Min(DayPlanCost.Of(wanted, stays), int.MaxValue));
    }
}

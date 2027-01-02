using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed record ProposeDayPlanQuery;

public sealed class ProposeDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
{
    private static readonly TimeSpan SearchSpan = TimeSpan.FromHours(48);

    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery query, CancellationToken cancellationToken)
    {
        var calls = await db.Calls.AsNoTracking()
            .Unplanned()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (calls.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var state = await harbour.ReadAsync(
            calls[0].RequestedArrival,
            calls.Max(call => call.RequestedArrival.Shift(SearchSpan + call.Stay)),
            cancellationToken);
        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToArray();
        var stays = planner.Plan(state, dayCalls);
        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();

        return new DayPlanResponse(
            [.. stays
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Where(call => !placed.Contains(call.PublicId)).Select(call => call.PublicId)],
            DayPlanCost.Of(dayCalls, stays));
    }
}

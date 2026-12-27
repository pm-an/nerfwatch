using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(IHarbourDbContext db, HarbourReader harbour, IDayPlanner planner)
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery query, CancellationToken cancellationToken)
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

        DayCall[] dayCalls = [.. calls.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var state = await harbour.ForRequestsAsync([.. dayCalls.Select(call => call.Visit)], cancellationToken);
        var stays = planner.Plan(state, dayCalls);
        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Where(call => !placed.Contains(call.PublicId)).Select(call => call.PublicId)],
            (int)Math.Min(DayPlanCost.Of(dayCalls, stays), int.MaxValue));
    }
}

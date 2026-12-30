using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class GetDayPlanHandler(IHarbourDb db, IDayPlanner planner) : IHandler<GetDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery request, CancellationToken cancellationToken)
    {
        var waiting = await db.Calls.AsNoTracking()
            .WithoutPlan()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        var state = await db.LoadStateAsync([], cancellationToken);
        List<DayCall> calls = [.. waiting.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var stays = planner.Plan(state, calls);

        var revisions = waiting.ToDictionary(call => call.Id, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [
                .. stays
                    .OrderBy(stay => stay.Arrival)
                    .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId])),
            ],
            [.. revisions.Keys.Where(id => !placed.Contains(id))],
            DayPlanCost.Of(calls, stays));
    }
}

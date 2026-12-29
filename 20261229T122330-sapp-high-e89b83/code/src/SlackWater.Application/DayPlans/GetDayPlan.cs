using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class GetDayPlanHandler(IHarbourDb db, IDayPlanner planner) : IHandler<GetDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery request, CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.Id)
            .ToListAsync(cancellationToken);
        var state = await db.ReadStateAsync(cancellationToken);
        var calls = open.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();

        var stays = planner.Plan(state, calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. stays.OrderBy(stay => stay.Arrival).Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Except(stays.Select(stay => stay.CallId))],
            DayPlanCost.Of(calls, stays));
    }
}

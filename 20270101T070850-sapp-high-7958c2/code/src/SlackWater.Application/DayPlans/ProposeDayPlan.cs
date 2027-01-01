using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(IHarbourDb db, HarbourReader harbour, IDayPlanner planner)
    : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var waiting = await db.Calls.AsNoTracking().ToBePlanned().ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        DayCall[] calls = [.. waiting.Select(call => new DayCall(call.Visit, call.Priority))];
        var possibleStays = Period.Covering(calls.Select(call => Period.Of(call.Visit.RequestedArrival, ArrivalGrid.Length + call.Visit.Stay)));
        var stays = planner.Plan(await harbour.ReadAsync(possibleStays, cancellationToken), calls);

        var revisions = waiting.ToDictionary(call => call.PublicId, call => call.Revision);
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. waiting.Select(call => call.PublicId).Except(stays.Select(stay => stay.CallId))],
            DayPlanCost.Of(calls, stays));
    }
}

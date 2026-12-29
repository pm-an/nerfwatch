using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlan;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
    : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery query, CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var calls = open.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var state = await harbour.StateForArrivalsAsync(
            calls.Min(call => call.Visit.RequestedArrival),
            calls.Max(call => call.Visit.RequestedArrival),
            ArrivalSteps.Horizon + calls.Max(call => call.Visit.Stay),
            cancellationToken);
        var stays = planner.Plan(state, calls);
        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. open.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)PlanCost.Of(calls, stays));
    }
}

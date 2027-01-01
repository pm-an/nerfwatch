using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(IHarbourDb db, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var open = await db.OpenCalls().ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var period = new Interval(
            open.Min(call => call.RequestedArrival),
            open.Max(call => call.RequestedArrival + call.Stay) + VisitPlanner.SearchWindow);
        var state = await db.StateAsync(period, cancellationToken);
        var calls = open.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var plan = planner.Plan(state, calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = plan.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. plan.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. open.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)Math.Min(int.MaxValue, DayPlanCost.Of(calls, plan)));
    }
}

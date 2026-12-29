using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class ProposeDayPlanHandler(IHarbourDb db, HarbourReader reader, IDayPlanner planner)
{
    private static readonly TimeSpan SearchSpan = TimeSpan.FromHours(48);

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

        var state = await reader.StateAsync(
            calls[0].RequestedArrival,
            calls[^1].RequestedArrival.Shift(SearchSpan),
            calls.Max(call => call.Stay),
            cancellationToken);
        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToArray();
        var plan = planner.Plan(state, dayCalls);
        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = plan.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. plan.OrderBy(stay => stay.Arrival).Select(stay =>
                new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Where(call => !planned.Contains(call.PublicId)).Select(call => call.PublicId)],
            DayCost.Of(dayCalls, plan));
    }
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;
using SlackWater.Domain.Calls;
using SlackWater.Domain.Planning;

namespace SlackWater.Application.DayPlans;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class GetDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
{
    public async Task<DayPlanResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        DayCall[] calls = [.. open.Select(call => new DayCall(call.ToVisit(), call.Priority))];
        var state = await harbour.ReadAsync(
            calls.Min(call => call.Visit.RequestedArrival),
            calls.Max(call => call.Visit.RequestedArrival.Shift(ArrivalGrid.Span + call.Visit.Stay)),
            cancellationToken);
        var planned = planner.Plan(state, calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = planned.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. planned
                .OrderBy(stay => stay.Arrival)
                .ThenBy(stay => stay.BerthCode, StringComparer.Ordinal)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. open.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)Math.Min(DayPlanCost.Of(calls, planned), int.MaxValue));
    }
}

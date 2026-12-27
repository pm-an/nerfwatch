using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

public sealed class GetDayPlanHandler(IHarbourDb db, HarbourReader reader, IDayPlanner planner)
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery query, CancellationToken cancellationToken)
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

        var state = await reader.StateAsync(calls.Select(GetSuggestionHandler.SuggestionSpan), cancellationToken);
        var dayCalls = calls.Select(call => new DayCall(call.ToVisit(), call.Priority)).ToList();
        var stays = planner.Plan(state, dayCalls);
        var revisions = calls.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays.Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. calls.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            (int)Math.Min(DayPlanCost.Of(dayCalls, stays), int.MaxValue));
    }
}

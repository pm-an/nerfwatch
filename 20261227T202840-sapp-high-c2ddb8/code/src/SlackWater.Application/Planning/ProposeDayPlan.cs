using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Planning;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
    : IUseCase<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var waiting = await db.Calls
            .AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var calls = waiting.ConvertAll(call => new DayCall(call.ToVisit(), call.Priority));
        var state = await harbour.StateAsync(
            waiting[0].RequestedArrival,
            waiting[^1].RequestedArrival,
            ArrivalSteps.Window + calls.Max(call => call.Visit.Stay),
            cancellationToken);
        var stays = planner.Plan(state, calls);
        var revisions = waiting.ToDictionary(call => call.PublicId, call => call.Revision);
        var placed = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [
                .. stays
                    .OrderBy(stay => stay.Arrival)
                    .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId])),
            ],
            [.. waiting.Select(call => call.PublicId).Where(id => !placed.Contains(id))],
            DayPlanCost.Of(calls, stays));
    }
}

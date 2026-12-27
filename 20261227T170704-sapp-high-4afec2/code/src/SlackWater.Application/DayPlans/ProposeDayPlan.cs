using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(IHarbourStore store, IDayPlanner planner) : IRequestHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var open = await store.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (open.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var state = await store.ReadStateAsync(
            open[0].RequestedArrival,
            open.Max(call => call.RequestedArrival.AddWithinCalendar(ArrivalWindow.Length + call.Stay)),
            cancellationToken);
        var calls = open.ConvertAll(call => new DayCall(call.ToVisit(), call.Priority));
        var stays = planner.Plan(state, calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. revisions.Keys.Where(id => !planned.Contains(id))],
            DayPlanCost.Of(calls, stays));
    }
}

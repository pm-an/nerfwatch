using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record ProposeDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class ProposeDayPlanHandler(IHarbourDb db, HarbourReader harbour, IDayPlanner planner)
    : IHandler<ProposeDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(ProposeDayPlanQuery request, CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);
        DayCall[] calls = [.. open.Select(call => new DayCall(call.Visit, call.Priority))];
        var stays = planner.Plan(await harbour.ReadAsync(cancellationToken), calls);

        var revisions = open.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. open.Select(call => call.PublicId).Where(id => !planned.Contains(id))],
            DayPlanCost.Of(calls, stays));
    }
}

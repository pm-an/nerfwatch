using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record GetDayPlanQuery;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);

internal sealed class GetDayPlanHandler(ISlackWaterDb db, HarbourReader harbour, IDayPlanner planner)
    : IRequestHandler<GetDayPlanQuery, DayPlanResponse>
{
    public async Task<Result<DayPlanResponse>> HandleAsync(GetDayPlanQuery request, CancellationToken cancellationToken)
    {
        var waiting = await db.Calls
            .AsNoTracking()
            .Where(CallQueries.NeedsPlan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            return new DayPlanResponse([], [], 0);
        }

        var calls = waiting.ConvertAll(call => new DayCall(call.ToVisit(), call.Priority));
        var periods = calls.ConvertAll(call => SearchPeriod.Of(call.Visit));
        var period = new Period(periods.Min(search => search.From), periods.Max(search => search.To));
        var state = await harbour.ReadStateAsync(period, cancellationToken);
        var stays = planner.Plan(state, calls);

        var revisions = waiting.ToDictionary(call => call.PublicId, call => call.Revision);
        var planned = stays.Select(stay => stay.CallId).ToHashSet();
        return new DayPlanResponse(
            [.. stays
                .OrderBy(stay => stay.Arrival)
                .Select(stay => new DayPlanStay(stay.CallId, stay.BerthCode, stay.Arrival, revisions[stay.CallId]))],
            [.. waiting.Select(call => call.PublicId).Where(id => !planned.Contains(id))],
            DayPlanCost.Of(calls, stays));
    }
}

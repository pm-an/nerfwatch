using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed class GetSuggestionHandler(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        var latestDeparture = HarbourTimes.Shift(call.RequestedArrival, VisitPlanner.Horizon + call.Stay);
        var state = await harbour.ReadAsync(call.RequestedArrival, latestDeparture, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

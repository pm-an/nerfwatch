using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourStore store, HarbourReader reader, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await store.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        var lastDeparture = call.RequestedArrival.Shift(PlanningGrid.Horizon + call.Stay);
        var state = await reader.StateAsync(call.RequestedArrival, lastDeparture, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());

        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}
